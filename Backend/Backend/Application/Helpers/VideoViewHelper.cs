using Backend.Application.Common;
using Backend.Application.Contracts.Videos;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Helpers;

public class VideoViewHelper
{
    public const int ProgressToleranceSeconds = 5;
    public const int MaxProgressWindowSeconds = 60;

    private readonly ApplicationDbContext _context;
    private readonly VideoHelper _videoHelper;

    public VideoViewHelper(ApplicationDbContext context, VideoHelper videoHelper)
    {
        _context = context;
        _videoHelper = videoHelper;
    }

    public async Task<OperationResult<ViewProgressResponse>> RecordProgressAsync(
        Guid videoId,
        Guid? viewerId,
        ViewProgressRequest? request,
        string? ipAddress = null,
        string? userAgent = null,
        CancellationToken cancellationToken = default)
    {
        return await RecordProgressCoreAsync(
            videoId,
            viewerId,
            request,
            ipAddress,
            userAgent,
            cancellationToken,
            allowRetry: true);
    }

    private async Task<OperationResult<ViewProgressResponse>> RecordProgressCoreAsync(
        Guid videoId,
        Guid? viewerId,
        ViewProgressRequest? request,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken,
        bool allowRetry)
    {
        if (request == null || request.SessionId == Guid.Empty)
        {
            return OperationResult<ViewProgressResponse>.BadRequest("Не указана сессия воспроизведения");
        }

        if (request.WatchedSeconds < 0)
        {
            return OperationResult<ViewProgressResponse>.BadRequest("Недопустимое значение просмотренного времени");
        }

        var now = DateTime.UtcNow;
        var session = await _context.VideoPlaybackSessions
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == request.SessionId, cancellationToken);

        if (session == null || session.VideoId != videoId)
        {
            return OperationResult<ViewProgressResponse>.NotFound("Сессия воспроизведения не найдена");
        }

        if (session.ExpiresAt <= now)
        {
            return OperationResult<ViewProgressResponse>.NotFound("Сессия воспроизведения истекла");
        }

        if (session.UserId != null && session.UserId != viewerId)
        {
            return OperationResult<ViewProgressResponse>.NotFound("Сессия воспроизведения не найдена");
        }

        var effectiveUserId = session.UserId ?? viewerId;

        var video = await _videoHelper.AccessibleVideos(effectiveUserId)
            .Where(item => item.Id == videoId && item.Status == VideoStatus.Ready)
            .Select(item => new { item.Id, item.ContentType, item.DurationSeconds })
            .FirstOrDefaultAsync(cancellationToken);

        if (video == null)
        {
            return OperationResult<ViewProgressResponse>.NotFound("Доступ к видео отозван");
        }

        var view = await _context.VideoViews
            .FirstOrDefaultAsync(item => item.SessionId == session.Id, cancellationToken);

        if (view != null && view.VideoId != videoId)
        {
            return OperationResult<ViewProgressResponse>.NotFound("Сессия воспроизведения не найдена");
        }

        if (view == null)
        {
            view = new VideoView
            {
                Id = Guid.NewGuid(),
                VideoId = videoId,
                UserId = effectiveUserId,
                AnonymousViewerId = effectiveUserId == null ? session.AnonymousViewerId : null,
                SessionId = session.Id,
                ViewedAt = now,
                WatchedSeconds = 0,
                Source = session.Source,
                IpAddress = ipAddress,
                UserAgent = userAgent
            };
            _context.VideoViews.Add(view);
        }
        else if (view.UserId == null && effectiveUserId != null)
        {
            view.UserId = effectiveUserId;
            view.AnonymousViewerId = null;
        }

        var lastProgressAt = view.LastProgressAt ?? session.CreatedAt;
        var elapsedSeconds = Math.Clamp((now - lastProgressAt).TotalSeconds, 0, MaxProgressWindowSeconds);
        var elapsedWholeSeconds = (int)Math.Floor(elapsedSeconds);
        var durationSeconds = video.DurationSeconds ?? 0;

        var allowedByTime = (long)view.WatchedSeconds + elapsedWholeSeconds;
        var remainingTolerance = Math.Max(0, ProgressToleranceSeconds - view.ToleranceUsedSeconds);
        var nextWatched = (int)Math.Min(request.WatchedSeconds, allowedByTime + remainingTolerance);
        if (durationSeconds > 0)
        {
            nextWatched = Math.Min(nextWatched, durationSeconds);
        }

        if (nextWatched < view.WatchedSeconds)
        {
            nextWatched = view.WatchedSeconds;
        }

        if (nextWatched > allowedByTime)
        {
            view.ToleranceUsedSeconds += (int)(nextWatched - allowedByTime);
        }

        view.WatchedSeconds = nextWatched;
        view.LastProgressAt = now;

        if (durationSeconds > 0 && nextWatched >= durationSeconds)
        {
            view.IsCompleted = true;
        }

        var qualifiedNow = false;
        if (!view.IsQualified)
        {
            var threshold = ResolveQualificationThreshold(video.ContentType, durationSeconds);
            if (threshold > 0 && nextWatched >= threshold)
            {
                view.IsQualified = true;
                view.QualifiedAt = now;
                qualifiedNow = true;
            }
        }

        if (qualifiedNow)
        {
            var trackedVideo = await _context.Videos
                .FirstOrDefaultAsync(item => item.Id == videoId, cancellationToken);
            if (trackedVideo != null)
            {
                trackedVideo.ViewsCount += 1;
            }
        }

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException) when (allowRetry)
        {
            _context.ChangeTracker.Clear();
            return await RecordProgressCoreAsync(
                videoId,
                viewerId,
                request,
                ipAddress,
                userAgent,
                cancellationToken,
                allowRetry: false);
        }

        return OperationResult<ViewProgressResponse>.Success(new ViewProgressResponse
        {
            ViewId = view.Id,
            SessionId = session.Id,
            WatchedSeconds = view.WatchedSeconds,
            IsQualified = view.IsQualified,
            IsCompleted = view.IsCompleted
        });
    }

    private static int ResolveQualificationThreshold(VideoContentType contentType, int durationSeconds)
    {
        if (contentType == VideoContentType.Short)
        {
            return durationSeconds > 0 ? (int)Math.Ceiling(durationSeconds * 0.5) : 0;
        }

        return durationSeconds > 0 ? Math.Min(30, durationSeconds) : 30;
    }
}
