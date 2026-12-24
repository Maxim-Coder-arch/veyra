using System.Globalization;
using System.Linq.Expressions;
using System.Text;
using Backend.Application.Common;
using Backend.Application.Contracts.Feed;
using Backend.Application.Contracts.Videos;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Backend.Application.Helpers;

public partial class VideoFeedHelper
{
    public const int MaxImpressionBatchSize = 100;

    private readonly ApplicationDbContext _context;
    private readonly IOptions<FeedSettings> _settings;

    public VideoFeedHelper(ApplicationDbContext context, IOptions<FeedSettings> settings)
    {
        _context = context;
        _settings = settings;
    }

    public Task<OperationResult<VideoFeedResponse>> GetFeedAsync(
        Guid? viewerId,
        int? limit,
        string? cursor,
        Guid? feedSessionId,
        VideoViewSource? source,
        VideoContentType? contentType,
        Guid? channelId,
        Guid? categoryId,
        CancellationToken cancellationToken = default) =>
        GetFeedCoreAsync(viewerId, limit, cursor, feedSessionId, source, contentType, channelId, categoryId, cancellationToken, allowRetry: true);

    private async Task<OperationResult<VideoFeedResponse>> GetFeedCoreAsync(
        Guid? viewerId,
        int? limit,
        string? cursor,
        Guid? feedSessionId,
        VideoViewSource? source,
        VideoContentType? contentType,
        Guid? channelId,
        Guid? categoryId,
        CancellationToken cancellationToken,
        bool allowRetry)
    {
        var settings = _settings.Value;
        var maxLimit = Math.Max(1, settings.MaxLimit);
        var defaultLimit = Math.Clamp(settings.DefaultLimit, 1, maxLimit);
        var resolvedLimit = limit is null or < 1 ? defaultLimit : Math.Min(limit.Value, maxLimit);

        DateTime? cursorPublishedAt = null;
        Guid? cursorVideoId = null;

        if (!string.IsNullOrWhiteSpace(cursor))
        {
            if (!TryDecodeCursor(cursor, out var publishedAt, out var videoId))
            {
                return OperationResult<VideoFeedResponse>.BadRequest("Некорректный курсор ленты");
            }

            cursorPublishedAt = publishedAt;
            cursorVideoId = videoId;
        }

        var resolvedSource = source ?? (channelId.HasValue ? VideoViewSource.Channel : VideoViewSource.Feed);
        if (!Enum.IsDefined(resolvedSource) || resolvedSource == VideoViewSource.Unknown)
        {
            return OperationResult<VideoFeedResponse>.BadRequest("Недопустимый источник ленты");
        }

        if (contentType is { } requestedType && !Enum.IsDefined(requestedType))
        {
            return OperationResult<VideoFeedResponse>.BadRequest("Недопустимый тип видео");
        }

        var query = PublicReadyVideos(viewerId, discover: channelId is null);
        if (channelId is { } channel)
        {
            if (!await ChannelHelper.AccessibleChannels(_context, viewerId)
                    .AnyAsync(item => item.Id == channel, cancellationToken))
            {
                return OperationResult<VideoFeedResponse>.NotFound();
            }

            query = query.Where(video => video.ChannelId == channel);
        }

        if (categoryId is { } category)
        {
            query = query.Where(video => video.CategoryId == category);
        }

        if (contentType is { } filter)
        {
            query = query.Where(video => video.ContentType == filter);
        }

        if (cursorPublishedAt is { } afterPublishedAt && cursorVideoId is { } afterVideoId)
        {
            query = query.Where(v =>
                (v.PublishedAt ?? v.CreatedAt) < afterPublishedAt ||
                ((v.PublishedAt ?? v.CreatedAt) == afterPublishedAt && v.Id.CompareTo(afterVideoId) < 0));
        }

        var rows = await query
            .OrderByDescending(v => v.PublishedAt ?? v.CreatedAt)
            .ThenByDescending(v => v.Id)
            .Take(resolvedLimit + 1)
            .Select(CardProjection)
            .ToListAsync(cancellationToken);

        var hasMore = rows.Count > resolvedLimit;
        if (hasMore)
        {
            rows.RemoveRange(resolvedLimit, rows.Count - resolvedLimit);
        }

        var now = DateTime.UtcNow;
        var session = await ResolveFeedSessionAsync(viewerId, feedSessionId, resolvedSource, now, cancellationToken);

        var items = await IssueCardsAsync(session, rows, cancellationToken);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException) when (allowRetry)
        {
            _context.ChangeTracker.Clear();
            return await GetFeedCoreAsync(
                viewerId,
                limit,
                cursor,
                feedSessionId,
                source,
                contentType,
                channelId,
                categoryId,
                cancellationToken,
                allowRetry: false);
        }

        var nextCursor = hasMore && rows.Count > 0
            ? EncodeCursor(rows[^1].PublishedAt, rows[^1].VideoId)
            : null;

        return OperationResult<VideoFeedResponse>.Success(new VideoFeedResponse
        {
            Items = items,
            NextCursor = nextCursor,
            HasMore = hasMore,
            FeedSessionId = session.Id
        });
    }

    public async Task<OperationResult<RecordFeedImpressionsResponse>> RecordImpressionsAsync(
        Guid? viewerId,
        RecordFeedImpressionsRequest? request,
        CancellationToken cancellationToken = default)
    {
        if (request == null || request.FeedSessionId == Guid.Empty)
        {
            return OperationResult<RecordFeedImpressionsResponse>.BadRequest("Не указана сессия ленты");
        }

        if (request.Items == null || request.Items.Count == 0)
        {
            return OperationResult<RecordFeedImpressionsResponse>.BadRequest("Список показов пуст");
        }

        if (request.Items.Count > MaxImpressionBatchSize)
        {
            return OperationResult<RecordFeedImpressionsResponse>.BadRequest(
                $"За один запрос можно передать не более {MaxImpressionBatchSize} показов");
        }

        var requested = new Dictionary<Guid, int>();
        foreach (var item in request.Items)
        {
            if (item == null || item.VideoId == Guid.Empty || item.Position < 0)
            {
                return OperationResult<RecordFeedImpressionsResponse>.BadRequest("Некорректный элемент показа");
            }

            requested.TryAdd(item.VideoId, item.Position);
        }

        var now = DateTime.UtcNow;
        var session = await _context.FeedSessions
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == request.FeedSessionId, cancellationToken);

        if (session == null ||
            session.ExpiresAt <= now ||
            (session.UserId != null && session.UserId != viewerId))
        {
            return OperationResult<RecordFeedImpressionsResponse>.NotFound("Сессия ленты не найдена или истекла");
        }

        var videoIds = requested.Keys.ToList();

        var issued = await _context.FeedSessionItems
            .AsNoTracking()
            .Where(item => item.FeedSessionId == session.Id && videoIds.Contains(item.VideoId))
            .Select(item => new { item.VideoId, item.Position })
            .ToListAsync(cancellationToken);
        var issuedPositions = issued.ToDictionary(item => item.VideoId, item => item.Position);

        var existing = await _context.FeedImpressions
            .AsNoTracking()
            .Where(item => item.FeedSessionId == session.Id && videoIds.Contains(item.VideoId))
            .Select(item => item.VideoId)
            .ToListAsync(cancellationToken);
        var existingVideoIds = existing.ToHashSet();

        var accepted = 0;
        foreach (var (videoId, position) in requested)
        {
            if (!issuedPositions.TryGetValue(videoId, out var issuedPosition) ||
                issuedPosition != position ||
                existingVideoIds.Contains(videoId))
            {
                continue;
            }

            _context.FeedImpressions.Add(new FeedImpression
            {
                Id = Guid.NewGuid(),
                FeedSessionId = session.Id,
                VideoId = videoId,
                UserId = viewerId,
                Source = session.Source,
                Position = position,
                CreatedAt = now
            });
            existingVideoIds.Add(videoId);
            accepted++;
        }

        if (accepted > 0)
        {
            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException)
            {
                _context.ChangeTracker.Clear();
                return OperationResult<RecordFeedImpressionsResponse>.ServiceUnavailable(
                    "Не удалось сохранить показы. Повторите запрос");
            }
        }

        return OperationResult<RecordFeedImpressionsResponse>.Success(new RecordFeedImpressionsResponse
        {
            AcceptedCount = accepted,
            IgnoredCount = request.Items.Count - accepted
        });
    }

    public async Task<OperationResult<RecordFeedClickResponse>> RecordClickAsync(
        Guid? viewerId,
        RecordFeedClickRequest? request,
        CancellationToken cancellationToken = default)
    {
        if (request == null || request.FeedSessionId == Guid.Empty || request.VideoId == Guid.Empty)
        {
            return OperationResult<RecordFeedClickResponse>.BadRequest("Не указана сессия ленты или видео");
        }

        var now = DateTime.UtcNow;
        var session = await _context.FeedSessions
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == request.FeedSessionId, cancellationToken);

        if (session == null ||
            session.ExpiresAt <= now ||
            (session.UserId != null && session.UserId != viewerId))
        {
            return OperationResult<RecordFeedClickResponse>.NotFound("Сессия ленты не найдена или истекла");
        }

        var impression = await _context.FeedImpressions
            .FirstOrDefaultAsync(
                item => item.FeedSessionId == session.Id && item.VideoId == request.VideoId,
                cancellationToken);

        if (impression == null || impression.UserId != viewerId)
        {
            return OperationResult<RecordFeedClickResponse>.NotFound("Показ не найден");
        }

        if (impression.ClickedAt != null)
        {
            return OperationResult<RecordFeedClickResponse>.Success(new RecordFeedClickResponse
            {
                Recorded = false
            });
        }

        impression.ClickedAt = now;

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            _context.ChangeTracker.Clear();
            return OperationResult<RecordFeedClickResponse>.ServiceUnavailable(
                "Не удалось сохранить клик. Повторите запрос");
        }

        return OperationResult<RecordFeedClickResponse>.Success(new RecordFeedClickResponse
        {
            Recorded = true
        });
    }

    private IQueryable<Video> PublicReadyVideos(Guid? viewerId, bool discover = true)
    {
        var hiddenAuthorIds = _context.User
            .Where(u => u.PrivacySettings != null &&
                (!u.PrivacySettings.IsProfilePublic || (discover && !u.PrivacySettings.IsDiscoverable)))
            .Select(u => u.Id);

        return _context.Videos
            .AsNoTracking()
            .Where(v => v.Status == VideoStatus.Ready && v.Visibility == VideoVisibility.Public)
            .Where(v => !hiddenAuthorIds.Contains(v.AuthorId) ||
                        (viewerId != null && v.AuthorId == viewerId));
    }

    private async Task<List<VideoFeedItemResponse>> IssueCardsAsync(
        FeedSession session,
        List<VideoCardResponse> cards,
        CancellationToken cancellationToken)
    {
        var videoIds = cards.Select(row => row.VideoId).ToList();
        var existingItems = videoIds.Count == 0
            ? new List<FeedSessionItem>()
            : await _context.FeedSessionItems
                .Where(item => item.FeedSessionId == session.Id && videoIds.Contains(item.VideoId))
                .ToListAsync(cancellationToken);

        var positions = existingItems.ToDictionary(item => item.VideoId, item => item.Position);
        var items = new List<VideoFeedItemResponse>(cards.Count);

        foreach (var card in cards)
        {
            if (!positions.TryGetValue(card.VideoId, out var position))
            {
                position = session.NextPosition;
                session.NextPosition++;

                _context.FeedSessionItems.Add(new FeedSessionItem
                {
                    Id = Guid.NewGuid(),
                    FeedSessionId = session.Id,
                    VideoId = card.VideoId,
                    Position = position
                });
                positions[card.VideoId] = position;
            }

            card.AuthorAvatarUrl = UserProfileHelper.NormalizeAvatarUrl(card.AuthorId, card.AuthorAvatarUrl);
            items.Add(new VideoFeedItemResponse
            {
                Position = position,
                Video = card
            });
        }

        return items;
    }

    private async Task<FeedSession> ResolveFeedSessionAsync(
        Guid? viewerId,
        Guid? feedSessionId,
        VideoViewSource source,
        DateTime now,
        CancellationToken cancellationToken)
    {
        if (feedSessionId is { } requestedId && requestedId != Guid.Empty)
        {
            var existing = await _context.FeedSessions
                .FirstOrDefaultAsync(session => session.Id == requestedId, cancellationToken);

            if (existing != null &&
                existing.HomeMode == null &&
                existing.ExpiresAt > now &&
                (existing.UserId == null || existing.UserId == viewerId))
            {
                return existing;
            }
        }

        return CreateFeedSession(viewerId, source, now);
    }

    private FeedSession CreateFeedSession(Guid? viewerId, VideoViewSource source, DateTime now)
    {
        var lifetime = TimeSpan.FromMinutes(Math.Max(1, _settings.Value.SessionLifetimeMinutes));
        var session = new FeedSession
        {
            Id = Guid.NewGuid(),
            UserId = viewerId,
            Source = source,
            NextPosition = 0,
            CreatedAt = now,
            ExpiresAt = now.Add(lifetime)
        };
        _context.FeedSessions.Add(session);

        return session;
    }

    private static string EncodeCursor(DateTime publishedAt, Guid videoId)
    {
        var ticks = DateTime.SpecifyKind(publishedAt, DateTimeKind.Utc).Ticks.ToString(CultureInfo.InvariantCulture);
        var payload = $"{ticks}:{videoId:N}";
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(payload))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private static bool TryDecodeCursor(string cursor, out DateTime publishedAt, out Guid videoId)
    {
        publishedAt = default;
        videoId = default;

        try
        {
            var normalized = cursor.Trim().Replace('-', '+').Replace('_', '/');
            var padding = normalized.Length % 4;
            if (padding > 0)
            {
                normalized = normalized.PadRight(normalized.Length + (4 - padding), '=');
            }

            var payload = Encoding.UTF8.GetString(Convert.FromBase64String(normalized));
            var separator = payload.IndexOf(':');
            if (separator <= 0 || separator == payload.Length - 1)
            {
                return false;
            }

            if (!long.TryParse(payload[..separator], NumberStyles.None, CultureInfo.InvariantCulture, out var ticks) ||
                !Guid.TryParseExact(payload[(separator + 1)..], "N", out var parsedId))
            {
                return false;
            }

            if (ticks < DateTime.MinValue.Ticks || ticks > DateTime.MaxValue.Ticks)
            {
                return false;
            }

            publishedAt = new DateTime(ticks, DateTimeKind.Utc);
            videoId = parsedId;
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    internal static readonly Expression<Func<Video, VideoCardResponse>> CardProjection = video =>
        new VideoCardResponse
        {
            VideoId = video.Id,
            Title = video.Title,
            Description = video.Description,
            ThumbnailUrl = video.CustomThumbnailKey != null || video.GeneratedThumbnailKey != null
                ? "/api/videos/" + video.Id.ToString() + "/thumbnail"
                : video.ThumbnaiUrl,
            DurationSeconds = video.DurationSeconds,
            ContentType = video.ContentType,
            PublishedAt = video.PublishedAt ?? video.CreatedAt,
            ViewsCount = video.ViewsCount,
            LikesCount = video.Reactions.Count(reaction => reaction.IsLike),
            DislikesCount = video.Reactions.Count(reaction => !reaction.IsLike),
            CategoryId = video.CategoryId,
            CategoryName = video.Category != null ? video.Category.Name : string.Empty,
            ChannelId = video.ChannelId,
            ChannelName = video.Channel != null ? video.Channel.Name : string.Empty,
            ChannelSlug = video.Channel != null ? video.Channel.Slug : string.Empty,
            ChannelAvatarUrl = video.Channel != null ? video.Channel.AvatarUrl : null,
            AuthorId = video.AuthorId,
            AuthorName = video.Author != null ? video.Author.DisplayName : string.Empty,
            AuthorAvatarUrl = video.Author != null ? video.Author.AvatarUrl : null
        };
}
