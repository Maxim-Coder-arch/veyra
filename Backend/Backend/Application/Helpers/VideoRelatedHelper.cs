using System.Globalization;
using Backend.Application.Common;
using Backend.Application.Contracts.Videos;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Helpers;

public class VideoRelatedHelper
{
    public const int DefaultLimit = 20;
    public const int MaxLimit = 50;

    // Не более двух видео одного автора подряд.
    public const int MaxConsecutiveSameAuthor = 2;

    private const int BatchSize = 100;
    private const long MaxPopularityViews = 100000;
    private const long MaxViewsPerScore = 100000;

    private readonly ApplicationDbContext _context;
    private readonly VideoHelper _videoHelper;

    public VideoRelatedHelper(ApplicationDbContext context, VideoHelper videoHelper)
    {
        _context = context;
        _videoHelper = videoHelper;
    }

    public async Task<OperationResult<RelatedVideosResponse>> GetRelatedAsync(
        Guid videoId,
        Guid? viewerId,
        int? limit,
        string? cursor,
        CancellationToken cancellationToken = default)
    {
        if (videoId == Guid.Empty)
        {
            return OperationResult<RelatedVideosResponse>.NotFound("Видео не найдено");
        }

        var current = await _videoHelper.AccessibleVideos(viewerId)
            .Where(v => v.Id == videoId)
            .Select(v => new { v.Id, v.CategoryId, v.ChannelId, v.AuthorId })
            .FirstOrDefaultAsync(cancellationToken);

        if (current == null)
        {
            return OperationResult<RelatedVideosResponse>.NotFound("Видео не найдено");
        }

        var resolvedLimit = limit is null or < 1 ? DefaultLimit : Math.Min(limit.Value, MaxLimit);

        RelatedCursor? startCursor = null;
        if (!string.IsNullOrWhiteSpace(cursor))
        {
            if (!TryParseCursor(cursor, out var parsed))
            {
                return OperationResult<RelatedVideosResponse>.BadRequest("Некорректный курсор");
            }

            startCursor = parsed;
        }

        var hiddenAuthorIds = _context.User
            .Where(u => u.PrivacySettings != null &&
                (!u.PrivacySettings.IsProfilePublic || !u.PrivacySettings.IsDiscoverable))
            .Select(u => u.Id);
        var viewer = viewerId ?? Guid.Empty;
        var currentVideoId = current.Id;
        var currentCategoryId = current.CategoryId;
        var currentChannelId = current.ChannelId;
        var currentAuthorId = current.AuthorId;

        IQueryable<RelatedRow> BuildQuery(RelatedCursor? after)
        {
            var query = _context.Videos
                .AsNoTracking()
                .Where(v => v.Status == VideoStatus.Ready &&
                            v.Visibility == VideoVisibility.Public &&
                            v.ContentType == VideoContentType.Video &&
                            v.Id != currentVideoId)
                .Where(v => !hiddenAuthorIds.Contains(v.AuthorId) || v.AuthorId == viewer)
                .Select(v => new RelatedRow
                {
                    VideoId = v.Id,
                    Title = v.Title,
                    Description = v.Description,
                    ThumbnailUrl = v.CustomThumbnailKey != null || v.GeneratedThumbnailKey != null
                        ? "/api/videos/" + v.Id.ToString() + "/thumbnail"
                        : v.ThumbnaiUrl,
                    DurationSeconds = v.DurationSeconds,
                    ContentType = v.ContentType,
                    PublishedAt = v.PublishedAt ?? v.CreatedAt,
                    ViewsCount = v.ViewsCount,
                    LikesCount = v.Reactions.Count(reaction => reaction.IsLike),
                    DislikesCount = v.Reactions.Count(reaction => !reaction.IsLike),
                    CategoryId = v.CategoryId,
                    CategoryName = v.Category != null ? v.Category.Name : string.Empty,
                    ChannelId = v.ChannelId,
                    ChannelName = v.Channel != null ? v.Channel.Name : string.Empty,
                    ChannelSlug = v.Channel != null ? v.Channel.Slug : string.Empty,
                    ChannelAvatarUrl = v.Channel != null ? v.Channel.AvatarUrl : null,
                    AuthorId = v.AuthorId,
                    AuthorName = v.Author != null ? v.Author.DisplayName : string.Empty,
                    AuthorAvatarUrl = v.Author != null ? v.Author.AvatarUrl : null,
                    // Детерминированный скоринг: категория, канал, автор, популярность.
                    // Свежесть учитывается следующим ключом сортировки (PublishedAt, затем Id).
                    Score = (v.CategoryId == currentCategoryId ? 1000L : 0L) +
                            (v.ChannelId == currentChannelId ? 400L : 0L) +
                            (v.AuthorId == currentAuthorId ? 100L : 0L) +
                            (v.ViewsCount > MaxViewsPerScore ? MaxViewsPerScore : v.ViewsCount) / 100L +
                            v.Reactions.Count(reaction => reaction.IsLike) * 10L
                });

            if (after is { } position)
            {
                var score = position.Score;
                var publishedAt = position.PublishedAt;
                var afterVideoId = position.VideoId;

                query = query.Where(row =>
                    row.Score < score ||
                    (row.Score == score &&
                     (row.PublishedAt < publishedAt ||
                      (row.PublishedAt == publishedAt && row.VideoId.CompareTo(afterVideoId) < 0))));
            }

            return query;
        }

        var lastAuthorId = startCursor?.LastAuthorId ?? Guid.Empty;
        var run = startCursor?.Run ?? 0;
        var scan = startCursor;
        var collected = new List<(VideoCardResponse Card, RelatedCursor State)>();
        var hasMore = false;

        while (true)
        {
            var batch = await BuildQuery(scan)
                .OrderByDescending(row => row.Score)
                .ThenByDescending(row => row.PublishedAt)
                .ThenByDescending(row => row.VideoId)
                .Take(BatchSize)
                .ToListAsync(cancellationToken);

            if (batch.Count == 0)
            {
                break;
            }

            foreach (var row in batch)
            {
                if (collected.Count > resolvedLimit)
                {
                    hasMore = true;
                    break;
                }

                if (row.AuthorId == lastAuthorId && run >= MaxConsecutiveSameAuthor)
                {
                    // Подряд идёт слишком много видео одного автора — пропускаем,
                    // чтобы выдача была разнообразнее.
                    scan = new RelatedCursor(row.Score, row.PublishedAt, row.VideoId, lastAuthorId, run);
                    continue;
                }

                if (row.AuthorId == lastAuthorId)
                {
                    run++;
                }
                else
                {
                    lastAuthorId = row.AuthorId;
                    run = 1;
                }

                var state = new RelatedCursor(row.Score, row.PublishedAt, row.VideoId, lastAuthorId, run);
                scan = state;
                collected.Add((ToCard(row), state));
            }

            if (hasMore || collected.Count > resolvedLimit || batch.Count < BatchSize)
            {
                break;
            }
        }

        if (collected.Count > resolvedLimit)
        {
            hasMore = true;
        }

        if (hasMore)
        {
            collected = collected.Take(resolvedLimit).ToList();
        }

        var items = collected.Select(entry => entry.Card).ToList();
        foreach (var card in items)
        {
            card.AuthorAvatarUrl = UserProfileHelper.NormalizeAvatarUrl(card.AuthorId, card.AuthorAvatarUrl);
        }

        var nextCursor = hasMore && collected.Count > 0
            ? EncodeCursor(collected[^1].State)
            : null;

        return OperationResult<RelatedVideosResponse>.Success(new RelatedVideosResponse
        {
            Items = items,
            NextCursor = nextCursor,
            HasMore = hasMore
        });
    }

    private static VideoCardResponse ToCard(RelatedRow row) => new()
    {
        VideoId = row.VideoId,
        Title = row.Title,
        Description = row.Description,
        ThumbnailUrl = row.ThumbnailUrl,
        DurationSeconds = row.DurationSeconds,
        ContentType = row.ContentType,
        PublishedAt = row.PublishedAt,
        ViewsCount = row.ViewsCount,
        LikesCount = row.LikesCount,
        DislikesCount = row.DislikesCount,
        CategoryId = row.CategoryId,
        CategoryName = row.CategoryName,
        ChannelId = row.ChannelId,
        ChannelName = row.ChannelName,
        ChannelSlug = row.ChannelSlug,
        ChannelAvatarUrl = row.ChannelAvatarUrl,
        AuthorId = row.AuthorId,
        AuthorName = row.AuthorName,
        AuthorAvatarUrl = row.AuthorAvatarUrl
    };

    private static string EncodeCursor(RelatedCursor cursor)
    {
        var utc = DateTime.SpecifyKind(cursor.PublishedAt, DateTimeKind.Utc);
        return CursorCodec.Encode(
            cursor.Score.ToString(CultureInfo.InvariantCulture),
            utc.Ticks.ToString(CultureInfo.InvariantCulture),
            cursor.VideoId.ToString("N"),
            cursor.LastAuthorId.ToString("N"),
            cursor.Run.ToString(CultureInfo.InvariantCulture));
    }

    private static bool TryParseCursor(string cursor, out RelatedCursor parsed)
    {
        parsed = default;
        if (!CursorCodec.TryDecode(cursor, 5, out var parts))
        {
            return false;
        }

        if (!long.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var score) ||
            score < 0 ||
            !long.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var ticks) ||
            ticks < DateTime.MinValue.Ticks ||
            ticks > DateTime.MaxValue.Ticks ||
            !Guid.TryParseExact(parts[2], "N", out var videoId) ||
            !Guid.TryParseExact(parts[3], "N", out var lastAuthorId) ||
            !int.TryParse(parts[4], NumberStyles.None, CultureInfo.InvariantCulture, out var run) ||
            run < 0 ||
            run > MaxConsecutiveSameAuthor)
        {
            return false;
        }

        parsed = new RelatedCursor(
            score,
            new DateTime(ticks, DateTimeKind.Utc),
            videoId,
            lastAuthorId,
            run);
        return true;
    }

    private sealed class RelatedRow
    {
        public Guid VideoId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string? ThumbnailUrl { get; set; }
        public int? DurationSeconds { get; set; }
        public VideoContentType ContentType { get; set; }
        public DateTime PublishedAt { get; set; }
        public long ViewsCount { get; set; }
        public int LikesCount { get; set; }
        public int DislikesCount { get; set; }
        public Guid CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public Guid ChannelId { get; set; }
        public string ChannelName { get; set; } = string.Empty;
        public string ChannelSlug { get; set; } = string.Empty;
        public string? ChannelAvatarUrl { get; set; }
        public Guid AuthorId { get; set; }
        public string AuthorName { get; set; } = string.Empty;
        public string? AuthorAvatarUrl { get; set; }
        public long Score { get; set; }
    }

    private readonly record struct RelatedCursor(
        long Score,
        DateTime PublishedAt,
        Guid VideoId,
        Guid LastAuthorId,
        int Run);
}
