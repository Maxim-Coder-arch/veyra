using System.Globalization;
using Backend.Application.Common;
using Backend.Application.Contracts.Library;
using Backend.Application.Contracts.Videos;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Helpers;

/// <summary>
/// Раздел «Ваша библиотека»: история просмотров, понравившиеся, подписки и видео,
/// под которыми пользователь оставлял комментарии. Все выборки привязаны к текущему
/// пользователю, отдают только доступные ему видео и используют cursor-пагинацию.
/// </summary>
public class UserLibraryHelper
{
    public const int DefaultLimit = 20;
    public const int MaxLimit = 50;

    private readonly ApplicationDbContext _context;
    private readonly VideoHelper _videoHelper;

    public UserLibraryHelper(ApplicationDbContext context, VideoHelper videoHelper)
    {
        _context = context;
        _videoHelper = videoHelper;
    }

    /// <summary>История просмотров: по одной записи на видео (последнее посещение), от новых к старым.</summary>
    public Task<OperationResult<LibraryPageResponse<LibraryHistoryItemResponse>>> GetHistoryAsync(
        Guid userId, int? limit, string? cursor, CancellationToken cancellationToken = default) =>
        GetHistoryAsync(userId, userId, limit, cursor, cancellationToken);

    public async Task<OperationResult<LibraryPageResponse<LibraryHistoryItemResponse>>> GetHistoryAsync(
        Guid userId, Guid? viewerId, int? limit, string? cursor, CancellationToken cancellationToken)
    {
        var owner = viewerId == userId;
        var profiles = ReadableProfiles(userId, owner)
            .Where(user => owner || (user.PrivacySettings != null && user.PrivacySettings.IsWatchHistoryPublic));
        if (!owner && !await profiles.AnyAsync(cancellationToken))
        {
            return OperationResult<LibraryPageResponse<LibraryHistoryItemResponse>>.NotFound();
        }

        var resolvedLimit = ResolveLimit(limit);
        if (!TryReadCursor(cursor, out var afterPosition, out var afterVideoId))
        {
            return OperationResult<LibraryPageResponse<LibraryHistoryItemResponse>>.BadRequest("Некорректный курсор");
        }

        var accessibleVideoIds = LibraryVideos(viewerId, owner).Select(video => video.Id);

        var query = _context.VideoViews
            .AsNoTracking()
            .Where(view => profiles.Select(user => (Guid?)user.Id).Contains(view.UserId) &&
                           accessibleVideoIds.Contains(view.VideoId))
            .GroupBy(view => view.VideoId)
            .Select(group => new HistoryRow
            {
                VideoId = group.Key,
                LastViewedAt = group.Max(view => view.LastProgressAt ?? view.ViewedAt)
            });

        if (afterPosition is { } position)
        {
            var afterId = afterVideoId;
            query = query.Where(row =>
                row.LastViewedAt < position ||
                (row.LastViewedAt == position && row.VideoId.CompareTo(afterId) < 0));
        }

        var rows = await query
            .OrderByDescending(row => row.LastViewedAt)
            .ThenByDescending(row => row.VideoId)
            .Take(resolvedLimit + 1)
            .ToListAsync(cancellationToken);

        var hasMore = rows.Count > resolvedLimit;
        if (hasMore)
        {
            rows.RemoveRange(resolvedLimit, rows.Count - resolvedLimit);
        }

        var videoIds = rows.Select(row => row.VideoId).ToList();
        var cards = await LoadCardsAsync(videoIds, viewerId, owner, cancellationToken);
        var progress = owner ? await LoadLastProgressAsync(userId, videoIds, cancellationToken) : new();

        var items = new List<LibraryHistoryItemResponse>(rows.Count);
        foreach (var row in rows)
        {
            // Видео могло стать недоступным после просмотра — такую запись не показываем.
            if (!cards.TryGetValue(row.VideoId, out var card))
            {
                continue;
            }

            progress.TryGetValue(row.VideoId, out var view);
            var watchedSeconds = view?.WatchedSeconds ?? 0;
            double? progressPercent = null;
            if (owner && card.DurationSeconds is > 0)
            {
                var percent = Math.Clamp(watchedSeconds * 100d / card.DurationSeconds.Value, 0d, 100d);
                progressPercent = Math.Round(percent, 1);
            }

            items.Add(new LibraryHistoryItemResponse
            {
                Video = card,
                LastViewedAt = row.LastViewedAt,
                WatchedSeconds = watchedSeconds,
                ProgressPercent = progressPercent,
                IsCompleted = view?.IsCompleted ?? false
            });
        }

        return OperationResult<LibraryPageResponse<LibraryHistoryItemResponse>>.Success(
            BuildPage(items, hasMore, rows.Count > 0 ? EncodeCursor(rows[^1].LastViewedAt, rows[^1].VideoId) : null));
    }

    /// <summary>Понравившиеся видео (только реакции IsLike = true), от новых реакций к старым.</summary>
    public Task<OperationResult<LibraryPageResponse<LibraryLikedItemResponse>>> GetLikedAsync(
        Guid userId, int? limit, string? cursor, CancellationToken cancellationToken = default) =>
        GetLikedAsync(userId, userId, limit, cursor, cancellationToken);

    public async Task<OperationResult<LibraryPageResponse<LibraryLikedItemResponse>>> GetLikedAsync(
        Guid userId, Guid? viewerId, int? limit, string? cursor, CancellationToken cancellationToken)
    {
        var owner = viewerId == userId;
        var profiles = ReadableProfiles(userId, owner)
            .Where(user => owner || (user.PrivacySettings != null && user.PrivacySettings.IsLikedVideosPublic));
        if (!owner && !await profiles.AnyAsync(cancellationToken))
        {
            return OperationResult<LibraryPageResponse<LibraryLikedItemResponse>>.NotFound();
        }

        var resolvedLimit = ResolveLimit(limit);
        if (!TryReadCursor(cursor, out var afterPosition, out var afterVideoId))
        {
            return OperationResult<LibraryPageResponse<LibraryLikedItemResponse>>.BadRequest("Некорректный курсор");
        }

        var accessibleVideoIds = LibraryVideos(viewerId, owner).Select(video => video.Id);

        var query = _context.VideoReactions
            .AsNoTracking()
            .Where(reaction => profiles.Select(user => user.Id).Contains(reaction.UserId) &&
                               reaction.IsLike &&
                               accessibleVideoIds.Contains(reaction.VideoId));

        if (afterPosition is { } position)
        {
            var afterId = afterVideoId;
            query = query.Where(reaction =>
                reaction.CreatedAt < position ||
                (reaction.CreatedAt == position && reaction.VideoId.CompareTo(afterId) < 0));
        }

        var rows = await query
            .OrderByDescending(reaction => reaction.CreatedAt)
            .ThenByDescending(reaction => reaction.VideoId)
            .Take(resolvedLimit + 1)
            .Select(reaction => new LikedRow
            {
                VideoId = reaction.VideoId,
                LikedAt = reaction.CreatedAt
            })
            .ToListAsync(cancellationToken);

        var hasMore = rows.Count > resolvedLimit;
        if (hasMore)
        {
            rows.RemoveRange(resolvedLimit, rows.Count - resolvedLimit);
        }

        var cards = await LoadCardsAsync(rows.Select(row => row.VideoId).ToList(), viewerId, owner, cancellationToken);

        var items = new List<LibraryLikedItemResponse>(rows.Count);
        foreach (var row in rows)
        {
            if (!cards.TryGetValue(row.VideoId, out var card))
            {
                continue;
            }

            items.Add(new LibraryLikedItemResponse
            {
                Video = card,
                LikedAt = row.LikedAt
            });
        }

        return OperationResult<LibraryPageResponse<LibraryLikedItemResponse>>.Success(
            BuildPage(items, hasMore, rows.Count > 0 ? EncodeCursor(rows[^1].LikedAt, rows[^1].VideoId) : null));
    }

    /// <summary>Подписки пользователя: каналы от новых подписок к старым.</summary>
    public Task<OperationResult<LibraryPageResponse<LibraryChannelItemResponse>>> GetSubscriptionsAsync(
        Guid userId, int? limit, string? cursor, CancellationToken cancellationToken = default) =>
        GetSubscriptionsAsync(userId, userId, limit, cursor, cancellationToken);

    public async Task<OperationResult<LibraryPageResponse<LibraryChannelItemResponse>>> GetSubscriptionsAsync(
        Guid userId, Guid? viewerId, int? limit, string? cursor, CancellationToken cancellationToken)
    {
        var owner = viewerId == userId;
        var profiles = ReadableProfiles(userId, owner)
            .Where(user => owner || user.PrivacySettings == null || user.PrivacySettings.IsSubscriptionsPublic);
        if (!owner && !await profiles.AnyAsync(cancellationToken))
        {
            return OperationResult<LibraryPageResponse<LibraryChannelItemResponse>>.NotFound();
        }

        var resolvedLimit = ResolveLimit(limit);
        if (!TryReadCursor(cursor, out var afterPosition, out var afterChannelId))
        {
            return OperationResult<LibraryPageResponse<LibraryChannelItemResponse>>.BadRequest("Некорректный курсор");
        }

        // Канал со скрытым профилем недоступен другим — как и в остальных выборках каналов.
        var query = _context.ChannelSubscriptions
            .AsNoTracking()
            .Where(subscription => profiles.Select(user => user.Id).Contains(subscription.UserId))
            .Where(subscription => subscription.Channel != null &&
                                   (subscription.Channel.User == null ||
                                    subscription.Channel.User.PrivacySettings == null ||
                                    subscription.Channel.User.PrivacySettings.IsProfilePublic));

        if (afterPosition is { } position)
        {
            var afterId = afterChannelId;
            query = query.Where(subscription =>
                subscription.CreatedAt < position ||
                (subscription.CreatedAt == position && subscription.ChannelId.CompareTo(afterId) < 0));
        }

        var rows = await query
            .OrderByDescending(subscription => subscription.CreatedAt)
            .ThenByDescending(subscription => subscription.ChannelId)
            .Take(resolvedLimit + 1)
            .Select(subscription => new SubscriptionRow
            {
                ChannelId = subscription.ChannelId,
                SubscribedAt = subscription.CreatedAt,
                ChannelName = subscription.Channel!.Name,
                ChannelSlug = subscription.Channel!.Slug,
                ChannelDescription = subscription.Channel!.Description,
                ChannelAvatarUrl = subscription.Channel!.AvatarUrl,
                ChannelBannerUrl = subscription.Channel!.BannerUrl,
                SubscribersCount = subscription.Channel!.Subscriptions.Count(),
                VideosCount = subscription.Channel!.Videos.Count(video =>
                    video.Status == VideoStatus.Ready && video.Visibility == VideoVisibility.Public)
            })
            .ToListAsync(cancellationToken);

        var hasMore = rows.Count > resolvedLimit;
        if (hasMore)
        {
            rows.RemoveRange(resolvedLimit, rows.Count - resolvedLimit);
        }

        var items = rows.Select(row => new LibraryChannelItemResponse
        {
            ChannelId = row.ChannelId,
            ChannelName = row.ChannelName,
            ChannelSlug = row.ChannelSlug,
            ChannelDescription = row.ChannelDescription,
            ChannelAvatarUrl = row.ChannelAvatarUrl,
            ChannelBannerUrl = row.ChannelBannerUrl,
            SubscribersCount = row.SubscribersCount,
            VideosCount = row.VideosCount,
            SubscribedAt = row.SubscribedAt
        }).ToList();

        return OperationResult<LibraryPageResponse<LibraryChannelItemResponse>>.Success(
            BuildPage(items, hasMore, rows.Count > 0 ? EncodeCursor(rows[^1].SubscribedAt, rows[^1].ChannelId) : null));
    }

    /// <summary>
    /// Видео, под которыми пользователь оставлял комментарии (включая ответы),
    /// по одному разу на видео и от последнего комментария к более раннему.
    /// </summary>
    public async Task<OperationResult<LibraryPageResponse<LibraryCommentedItemResponse>>> GetCommentedAsync(
        Guid userId,
        int? limit,
        string? cursor,
        CancellationToken cancellationToken = default)
    {
        var resolvedLimit = ResolveLimit(limit);
        if (!TryReadCursor(cursor, out var afterPosition, out var afterVideoId))
        {
            return OperationResult<LibraryPageResponse<LibraryCommentedItemResponse>>.BadRequest("Некорректный курсор");
        }

        var accessibleVideoIds = AccessibleVideoIds(userId);

        var query = _context.Comments
            .AsNoTracking()
            .Where(comment => comment.AuthorId == userId &&
                              !comment.IsDeleted &&
                              accessibleVideoIds.Contains(comment.VideoId))
            .GroupBy(comment => comment.VideoId)
            .Select(group => new CommentedRow
            {
                VideoId = group.Key,
                LastCommentedAt = group.Max(comment => comment.CreatedAt),
                UserCommentsCount = group.Count()
            });

        if (afterPosition is { } position)
        {
            var afterId = afterVideoId;
            query = query.Where(row =>
                row.LastCommentedAt < position ||
                (row.LastCommentedAt == position && row.VideoId.CompareTo(afterId) < 0));
        }

        var rows = await query
            .OrderByDescending(row => row.LastCommentedAt)
            .ThenByDescending(row => row.VideoId)
            .Take(resolvedLimit + 1)
            .ToListAsync(cancellationToken);

        var hasMore = rows.Count > resolvedLimit;
        if (hasMore)
        {
            rows.RemoveRange(resolvedLimit, rows.Count - resolvedLimit);
        }

        var cards = await LoadCardsAsync(rows.Select(row => row.VideoId).ToList(), userId, owner: true, cancellationToken);

        var items = new List<LibraryCommentedItemResponse>(rows.Count);
        foreach (var row in rows)
        {
            if (!cards.TryGetValue(row.VideoId, out var card))
            {
                continue;
            }

            items.Add(new LibraryCommentedItemResponse
            {
                Video = card,
                LastCommentedAt = row.LastCommentedAt,
                UserCommentsCount = row.UserCommentsCount
            });
        }

        return OperationResult<LibraryPageResponse<LibraryCommentedItemResponse>>.Success(
            BuildPage(items, hasMore, rows.Count > 0 ? EncodeCursor(rows[^1].LastCommentedAt, rows[^1].VideoId) : null));
    }

    private IQueryable<User> ReadableProfiles(Guid userId, bool owner) =>
        _context.User.Where(user => user.Id == userId && (owner ||
            (user.Status == UserStatus.Active && (user.PrivacySettings == null || user.PrivacySettings.IsProfilePublic))));

    private IQueryable<Video> LibraryVideos(Guid? viewerId, bool owner)
    {
        if (owner)
        {
            return _videoHelper.AccessibleVideos(viewerId);
        }

        return _videoHelper.AccessibleVideos(null).Where(video => video.Visibility == VideoVisibility.Public);
    }

    private IQueryable<Guid> AccessibleVideoIds(Guid userId) =>
        _videoHelper.AccessibleVideos(userId).Select(video => video.Id);

    /// <summary>Карточки видео одним запросом (без N+1), с теми же правилами доступа, что и остальные выдачи.</summary>
    private async Task<Dictionary<Guid, VideoCardResponse>> LoadCardsAsync(
        List<Guid> videoIds,
        Guid? viewerId,
        bool owner,
        CancellationToken cancellationToken)
    {
        if (videoIds.Count == 0)
        {
            return new Dictionary<Guid, VideoCardResponse>();
        }

        var cards = await LibraryVideos(viewerId, owner)
            .Where(video => videoIds.Contains(video.Id))
            .Select(VideoFeedHelper.CardProjection)
            .ToListAsync(cancellationToken);

        foreach (var card in cards)
        {
            card.AuthorAvatarUrl = UserProfileHelper.NormalizeAvatarUrl(card.AuthorId, card.AuthorAvatarUrl);
        }

        return cards.ToDictionary(card => card.VideoId);
    }

    /// <summary>Последний прогресс пользователя по каждому из видео (одна запись на видео).</summary>
    private async Task<Dictionary<Guid, LastProgress>> LoadLastProgressAsync(
        Guid userId,
        List<Guid> videoIds,
        CancellationToken cancellationToken)
    {
        var result = new Dictionary<Guid, LastProgress>();
        if (videoIds.Count == 0)
        {
            return result;
        }

        var views = await _context.VideoViews
            .AsNoTracking()
            .Where(view => view.UserId == userId && videoIds.Contains(view.VideoId))
            .OrderByDescending(view => view.LastProgressAt ?? view.ViewedAt)
            .ThenByDescending(view => view.ViewedAt)
            .ThenByDescending(view => view.Id)
            .Select(view => new
            {
                view.VideoId,
                view.WatchedSeconds,
                view.IsCompleted
            })
            .ToListAsync(cancellationToken);

        foreach (var view in views)
        {
            result.TryAdd(view.VideoId, new LastProgress(view.WatchedSeconds, view.IsCompleted));
        }

        return result;
    }

    private static int ResolveLimit(int? limit) =>
        limit is null or < 1 ? DefaultLimit : Math.Min(limit.Value, MaxLimit);

    private static LibraryPageResponse<T> BuildPage<T>(List<T> items, bool hasMore, string? nextCursor) => new()
    {
        Items = items,
        HasMore = hasMore,
        NextCursor = hasMore ? nextCursor : null
    };

    private static string EncodeCursor(DateTime position, Guid id)
    {
        var utc = DateTime.SpecifyKind(position, DateTimeKind.Utc);
        return CursorCodec.Encode(
            utc.Ticks.ToString(CultureInfo.InvariantCulture),
            id.ToString("N"));
    }

    private static bool TryReadCursor(string? cursor, out DateTime? position, out Guid id)
    {
        position = null;
        id = Guid.Empty;

        if (string.IsNullOrWhiteSpace(cursor))
        {
            return true;
        }

        if (!CursorCodec.TryDecode(cursor, 2, out var parts) ||
            !long.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var ticks) ||
            ticks < DateTime.MinValue.Ticks ||
            ticks > DateTime.MaxValue.Ticks ||
            !Guid.TryParseExact(parts[1], "N", out id))
        {
            return false;
        }

        position = new DateTime(ticks, DateTimeKind.Utc);
        return true;
    }

    private sealed class HistoryRow
    {
        public Guid VideoId { get; set; }
        public DateTime LastViewedAt { get; set; }
    }

    private sealed class LikedRow
    {
        public Guid VideoId { get; set; }
        public DateTime LikedAt { get; set; }
    }

    private sealed class CommentedRow
    {
        public Guid VideoId { get; set; }
        public DateTime LastCommentedAt { get; set; }
        public int UserCommentsCount { get; set; }
    }

    private sealed class SubscriptionRow
    {
        public Guid ChannelId { get; set; }
        public DateTime SubscribedAt { get; set; }
        public string ChannelName { get; set; } = string.Empty;
        public string ChannelSlug { get; set; } = string.Empty;
        public string? ChannelDescription { get; set; }
        public string? ChannelAvatarUrl { get; set; }
        public string? ChannelBannerUrl { get; set; }
        public int SubscribersCount { get; set; }
        public int VideosCount { get; set; }
    }

    private sealed record LastProgress(int WatchedSeconds, bool IsCompleted);
}
