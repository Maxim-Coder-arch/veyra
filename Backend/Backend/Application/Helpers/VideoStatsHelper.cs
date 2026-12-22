using Backend.Application.Common;
using Backend.Application.Contracts.Videos;
using Backend.Domain.Entities;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Backend.Application.Helpers;

public class VideoStatsHelper
{
    public const int MinRecalculationWindowHours = 30 * 24;

    private readonly ApplicationDbContext _context;
    private readonly IOptions<VideoStatsSettings> _settings;

    public VideoStatsHelper(ApplicationDbContext context, IOptions<VideoStatsSettings> settings)
    {
        _context = context;
        _settings = settings;
    }

    public async Task<OperationResult<VideoStatsResponse>> GetVideoStatsAsync(
        Guid userId,
        Guid videoId,
        CancellationToken cancellationToken = default)
    {
        var video = await _context.Videos
            .AsNoTracking()
            .Where(item => item.Id == videoId && item.AuthorId == userId)
            .Select(item => new { item.Id, item.ViewsCount })
            .FirstOrDefaultAsync(cancellationToken);

        if (video == null)
        {
            return OperationResult<VideoStatsResponse>.NotFound("Видео не найдено");
        }

        var hourly = await _context.VideoStatsHourly
            .AsNoTracking()
            .Where(item => item.VideoId == videoId && (item.ViewsCount > 0 || item.ImpressionsCount > 0))
            .Select(item => new { item.UpdatedAt })
            .ToListAsync(cancellationToken);
        DateTime? updatedAt = hourly.Count == 0 ? null : hourly.Max(item => item.UpdatedAt);

        var qualifiedViews = _context.VideoViews
            .AsNoTracking()
            .Where(view => view.VideoId == videoId && view.IsQualified);

        var qualifiedCount = await qualifiedViews.CountAsync(cancellationToken);
        var completedCount = await qualifiedViews.CountAsync(view => view.IsCompleted, cancellationToken);
        var watchSeconds = await qualifiedViews.SumAsync(view => (long?)view.WatchedSeconds, cancellationToken) ?? 0L;
        var uniqueViewers = await qualifiedViews
            .Select(view => view.UserId ?? view.SessionId ?? view.Id)
            .Distinct()
            .CountAsync(cancellationToken);

        var likesCount = await _context.VideoReactions
            .AsNoTracking()
            .CountAsync(reaction => reaction.VideoId == videoId && reaction.IsLike, cancellationToken);
        var dislikesCount = await _context.VideoReactions
            .AsNoTracking()
            .CountAsync(reaction => reaction.VideoId == videoId && !reaction.IsLike, cancellationToken);
        var commentsCount = await _context.Comments
            .AsNoTracking()
            .CountAsync(comment => comment.VideoId == videoId && !comment.IsDeleted, cancellationToken);
        var impressionsCount = await _context.FeedImpressions
            .AsNoTracking()
            .CountAsync(impression => impression.VideoId == videoId, cancellationToken);

        var now = DateTime.UtcNow;
        var intervals = new VideoStatsIntervalsResponse
        {
            Hour = await BuildIntervalAsync(videoId, FloorToHour(now.AddHours(-1)), cancellationToken),
            Day = await BuildIntervalAsync(videoId, FloorToHour(now.AddDays(-1)), cancellationToken),
            Week = await BuildIntervalAsync(videoId, FloorToHour(now.AddDays(-7)), cancellationToken),
            Month = await BuildIntervalAsync(videoId, FloorToHour(now.AddDays(-30)), cancellationToken)
        };

        return OperationResult<VideoStatsResponse>.Success(new VideoStatsResponse
        {
            VideoId = videoId,
            Total = new VideoStatsTotalsResponse
            {
                ViewsCount = video.ViewsCount,
                UniqueViewersCount = uniqueViewers,
                LikesCount = likesCount,
                DislikesCount = dislikesCount,
                CommentsCount = commentsCount,
                ImpressionsCount = impressionsCount,
                AverageWatchDuration = qualifiedCount == 0 ? 0 : (double)watchSeconds / qualifiedCount,
                CompletionRate = qualifiedCount == 0 ? 0 : (double)completedCount / qualifiedCount,
                UpdatedAt = updatedAt
            },
            Intervals = intervals
        });
    }

    public async Task<int> RecalculateAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var windowHours = Math.Max(MinRecalculationWindowHours, _settings.Value.RecalculationWindowHours);
        var from = FloorToHour(now.AddHours(-windowHours));
        var toExclusive = FloorToHour(now).AddHours(1);
        return await RecalculateRangeAsync(from, toExclusive, null, cancellationToken);
    }

    public async Task<int> RecalculateVideoAsync(
        Guid videoId,
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default)
    {
        var fromHour = FloorToHour(from);
        var toExclusive = FloorToHour(to).AddHours(1);
        return await RecalculateRangeAsync(fromHour, toExclusive, videoId, cancellationToken);
    }

    private async Task<VideoStatsIntervalResponse> BuildIntervalAsync(
        Guid videoId,
        DateTime from,
        CancellationToken cancellationToken)
    {
        var rows = await _context.VideoStatsHourly
            .AsNoTracking()
            .Where(item => item.VideoId == videoId && item.HourStart >= from)
            .Select(item => new
            {
                item.ViewsCount,
                item.CompletedViewsCount,
                item.WatchSecondsTotal,
                item.ImpressionsCount
            })
            .ToListAsync(cancellationToken);

        var viewsCount = rows.Sum(item => (long)item.ViewsCount);
        var completedCount = rows.Sum(item => (long)item.CompletedViewsCount);
        var watchSeconds = rows.Sum(item => item.WatchSecondsTotal);
        var impressionsCount = rows.Sum(item => (long)item.ImpressionsCount);

        var uniqueViewers = await _context.VideoViews
            .AsNoTracking()
            .Where(view =>
                view.VideoId == videoId &&
                view.IsQualified &&
                view.QualifiedAt != null &&
                view.QualifiedAt >= from)
            .Select(view => view.UserId ?? view.SessionId ?? view.Id)
            .Distinct()
            .CountAsync(cancellationToken);

        return new VideoStatsIntervalResponse
        {
            ViewsCount = viewsCount,
            UniqueViewersCount = uniqueViewers,
            ImpressionsCount = impressionsCount,
            AverageWatchDuration = viewsCount == 0 ? 0 : (double)watchSeconds / viewsCount,
            CompletionRate = viewsCount == 0 ? 0 : (double)completedCount / viewsCount
        };
    }

    private async Task<int> RecalculateRangeAsync(
        DateTime from,
        DateTime toExclusive,
        Guid? videoId,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        var viewQuery = _context.VideoViews
            .AsNoTracking()
            .Where(view =>
                view.IsQualified &&
                view.QualifiedAt != null &&
                view.QualifiedAt >= from &&
                view.QualifiedAt < toExclusive);
        var impressionQuery = _context.FeedImpressions
            .AsNoTracking()
            .Where(impression => impression.CreatedAt >= from && impression.CreatedAt < toExclusive);

        if (videoId is { } filterVideoId)
        {
            viewQuery = viewQuery.Where(view => view.VideoId == filterVideoId);
            impressionQuery = impressionQuery.Where(impression => impression.VideoId == filterVideoId);
        }

        var views = await viewQuery
            .Select(view => new { view.VideoId, view.QualifiedAt, view.WatchedSeconds, view.IsCompleted })
            .ToListAsync(cancellationToken);
        var impressions = await impressionQuery
            .Select(impression => new { impression.VideoId, impression.CreatedAt })
            .ToListAsync(cancellationToken);

        var buckets = new Dictionary<(Guid VideoId, DateTime HourStart), StatsBucket>();
        foreach (var view in views)
        {
            var hour = FloorToHour(view.QualifiedAt!.Value);
            var bucket = GetOrAddBucket(buckets, view.VideoId, hour);
            bucket.ViewsCount++;
            if (view.IsCompleted)
            {
                bucket.CompletedViewsCount++;
            }

            bucket.WatchSecondsTotal += view.WatchedSeconds;
        }

        foreach (var impression in impressions)
        {
            var hour = FloorToHour(impression.CreatedAt);
            var bucket = GetOrAddBucket(buckets, impression.VideoId, hour);
            bucket.ImpressionsCount++;
        }

        var totalViewsStartedAt = await _context.VideoStatsCollection
            .Where(item => item.Id == VideoStatsCollection.SingletonId)
            .Select(item => (DateTime?)item.TotalViewsStartedAt)
            .SingleOrDefaultAsync(cancellationToken);

        if (totalViewsStartedAt is { } startedAt && startedAt < toExclusive)
        {
            var totalFrom = from > startedAt ? from : startedAt;
            var totalViewQuery = _context.VideoViews.AsNoTracking()
                .Where(view => view.ViewedAt >= totalFrom && view.ViewedAt < toExclusive);

            if (videoId is { } totalVideoId)
            {
                totalViewQuery = totalViewQuery.Where(view => view.VideoId == totalVideoId);
            }

            await foreach (var view in totalViewQuery.Select(view => new { view.VideoId, view.ViewedAt })
                .AsAsyncEnumerable().WithCancellation(cancellationToken))
            {
                GetOrAddBucket(buckets, view.VideoId, FloorToHour(view.ViewedAt)).TotalViewsCount++;
            }
        }

        var existingQuery = _context.VideoStatsHourly
            .Where(item => item.HourStart >= from && item.HourStart < toExclusive);
        if (videoId is { } filterId)
        {
            existingQuery = existingQuery.Where(item => item.VideoId == filterId);
        }

        var existing = await existingQuery.ToListAsync(cancellationToken);
        var existingByKey = existing.ToDictionary(item => (item.VideoId, item.HourStart));

        var affectedVideoIds = buckets
            .Where(item => item.Value.ViewsCount > 0 || item.Value.ImpressionsCount > 0)
            .Select(item => item.Key.VideoId)
            .Concat(existing.Where(item => item.ViewsCount > 0 || item.ImpressionsCount > 0).Select(item => item.VideoId))
            .Distinct()
            .ToList();

        var processed = 0;
        var touchedKeys = new HashSet<(Guid VideoId, DateTime HourStart)>();

        foreach (var (key, bucket) in buckets)
        {
            if (existingByKey.TryGetValue(key, out var row))
            {
                row.TotalViewsCount = bucket.TotalViewsCount;
                row.ViewsCount = bucket.ViewsCount;
                row.CompletedViewsCount = bucket.CompletedViewsCount;
                row.WatchSecondsTotal = bucket.WatchSecondsTotal;
                row.ImpressionsCount = bucket.ImpressionsCount;
                row.UpdatedAt = now;
            }
            else
            {
                _context.VideoStatsHourly.Add(new Domain.Entities.VideoStatsHourly
                {
                    VideoId = key.VideoId,
                    HourStart = key.HourStart,
                    TotalViewsCount = bucket.TotalViewsCount,
                    ViewsCount = bucket.ViewsCount,
                    CompletedViewsCount = bucket.CompletedViewsCount,
                    WatchSecondsTotal = bucket.WatchSecondsTotal,
                    ImpressionsCount = bucket.ImpressionsCount,
                    UpdatedAt = now
                });
            }

            touchedKeys.Add(key);
            processed++;
        }

        foreach (var row in existing)
        {
            var key = (row.VideoId, row.HourStart);
            if (touchedKeys.Contains(key))
            {
                continue;
            }

            _context.VideoStatsHourly.Remove(row);
            processed++;
        }

        if (affectedVideoIds.Count > 0)
        {
            var counts = await _context.VideoViews
                .AsNoTracking()
                .Where(view => view.IsQualified && affectedVideoIds.Contains(view.VideoId))
                .GroupBy(view => view.VideoId)
                .Select(group => new { VideoId = group.Key, Count = group.Count() })
                .ToListAsync(cancellationToken);
            var countByVideo = counts.ToDictionary(item => item.VideoId, item => (long)item.Count);

            var videos = await _context.Videos
                .Where(item => affectedVideoIds.Contains(item.Id))
                .ToListAsync(cancellationToken);
            foreach (var video in videos)
            {
                video.ViewsCount = countByVideo.GetValueOrDefault(video.Id, 0L);
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
        return processed;
    }

    private static StatsBucket GetOrAddBucket(
        Dictionary<(Guid VideoId, DateTime HourStart), StatsBucket> buckets,
        Guid videoId,
        DateTime hour)
    {
        var key = (videoId, hour);
        if (!buckets.TryGetValue(key, out var bucket))
        {
            bucket = new StatsBucket();
            buckets[key] = bucket;
        }

        return bucket;
    }

    private static DateTime FloorToHour(DateTime value)
    {
        var utc = value.Kind == DateTimeKind.Utc ? value : value.ToUniversalTime();
        return new DateTime(utc.Year, utc.Month, utc.Day, utc.Hour, 0, 0, DateTimeKind.Utc);
    }

    private sealed class StatsBucket
    {
        public int TotalViewsCount { get; set; }
        public int ViewsCount { get; set; }
        public int CompletedViewsCount { get; set; }
        public long WatchSecondsTotal { get; set; }
        public int ImpressionsCount { get; set; }
    }
}
