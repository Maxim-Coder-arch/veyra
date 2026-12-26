using System.Globalization;
using Backend.Application.Common;
using Backend.Application.Contracts.Feed;
using Backend.Application.Contracts.Videos;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Helpers;

public partial class VideoFeedHelper
{
    private const int HomePageSize = 20;
    private const int ShortsLimit = 8;
    private const int PersonalizationThreshold = 5;
    private const int HomeRankingWindow = 100;
    private const string HomeAlgorithmVersion = "home-v1";

    public async Task<OperationResult<HomeFeedResponse>> GetHomeAsync(
        Guid? viewerId,
        string? cursor,
        Guid? feedSessionId,
        Guid? categoryId,
        CancellationToken cancellationToken)
    {
        var start = 0;
        var continuation = cursor != null || feedSessionId != null;
        if (continuation && (feedSessionId == null ||
            !int.TryParse(cursor, NumberStyles.None, CultureInfo.InvariantCulture, out start) || start <= 0))
        {
            return OperationResult<HomeFeedResponse>.BadRequest("Некорректный курсор главной");
        }

        try
        {
            return await GetHomePageAsync(viewerId, feedSessionId, categoryId, start, cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Concurrent requests for the same cursor may both try to issue the same positions.
            _context.ChangeTracker.Clear();
            return await GetHomePageAsync(viewerId, feedSessionId, categoryId, start, cancellationToken);
        }
    }

    private async Task<OperationResult<HomeFeedResponse>> GetHomePageAsync(
        Guid? viewerId,
        Guid? feedSessionId,
        Guid? categoryId,
        int start,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var session = feedSessionId.HasValue
            ? await _context.FeedSessions.SingleOrDefaultAsync(
                item => item.Id == feedSessionId && item.HomeMode != null &&
                        item.HomeCategoryId == categoryId &&
                        item.UserId == viewerId && item.ExpiresAt > now, cancellationToken)
            : CreateFeedSession(viewerId, VideoViewSource.Feed, now);

        if (session == null)
        {
            return OperationResult<HomeFeedResponse>.NotFound("Сессия главной не найдена или истекла");
        }

        session.HomeCategoryId = categoryId;

        if (start > session.NextPosition)
        {
            return OperationResult<HomeFeedResponse>.BadRequest("Некорректная позиция курсора главной");
        }

        var interests = await GetHomeInterestsAsync(viewerId, session.CreatedAt, cancellationToken);
        session.HomeMode ??= interests.Length > 0 ? HomeFeedMode.Personalized : HomeFeedMode.Popular;
        Guid[] preferredCategories = session.HomeMode == HomeFeedMode.Personalized ? interests : [];
        var eligible = PublicReadyVideos(viewerId)
            .Where(video => (video.PublishedAt ?? video.CreatedAt) <= session.CreatedAt);
        if (categoryId is Guid category)
        {
            eligible = eligible.Where(video => video.CategoryId == category);
        }
        var issued = _context.FeedSessionItems.Where(item => item.FeedSessionId == session.Id);
        var remaining = eligible.Where(video => !issued.Any(item => item.VideoId == video.Id));
        var regular = remaining.Where(video => video.ContentType == VideoContentType.Video);

        var shorts = new List<VideoFeedItemResponse>();
        List<VideoFeedItemResponse> items;
        int nextPosition;
        bool hasMore;
        if (start < session.NextPosition)
        {
            // A retry returns the positions already issued for this page, with current access checks.
            nextPosition = start + Math.Min(HomePageSize, session.NextPosition - start);
            var positions = await issued
                .Where(item => item.Position >= start && item.Position < nextPosition)
                .ToDictionaryAsync(item => item.VideoId, item => item.Position, cancellationToken);
            var videoIds = positions.Keys.ToArray();
            var cards = await eligible
                .Where(video => video.ContentType == VideoContentType.Video && videoIds.Contains(video.Id))
                .Select(CardProjection)
                .ToListAsync(cancellationToken);
            items = await IssueCardsAsync(session, cards.OrderBy(card => positions[card.VideoId]).ToList(), cancellationToken);
            hasMore = nextPosition < session.NextPosition || await regular.AnyAsync(cancellationToken);
        }
        else
        {
            if (feedSessionId == null)
            {
                var shortCards = await RankHomeAsync(
                    remaining.Where(video => video.ContentType == VideoContentType.Short),
                    preferredCategories, session.CreatedAt, ShortsLimit, cancellationToken);
                shorts = await IssueCardsAsync(session, shortCards, cancellationToken);
            }

            var ranked = await RankHomeAsync(
                regular, preferredCategories, session.CreatedAt, HomePageSize + 1, cancellationToken);
            hasMore = ranked.Count > HomePageSize;
            items = await IssueCardsAsync(session, ranked.Take(HomePageSize).ToList(), cancellationToken);
            nextPosition = session.NextPosition;
            await _context.SaveChangesAsync(cancellationToken);
        }

        return OperationResult<HomeFeedResponse>.Success(new HomeFeedResponse
        {
            Mode = session.HomeMode.Value,
            AlgorithmVersion = HomeAlgorithmVersion,
            Shorts = shorts,
            Items = items,
            FeedSessionId = session.Id,
            NextCursor = hasMore ? nextPosition.ToString(CultureInfo.InvariantCulture) : null,
            HasMore = hasMore
        });
    }

    private async Task<Guid[]> GetHomeInterestsAsync(
        Guid? viewerId, DateTime before, CancellationToken cancellationToken)
    {
        if (viewerId == null) return [];

        var categories = await _context.VideoViews.AsNoTracking()
            .Where(view => view.UserId == viewerId && view.IsQualified &&
                           (view.QualifiedAt ?? view.ViewedAt) <= before && view.Video != null)
            .Select(view => new { view.VideoId, view.Video!.CategoryId })
            .Distinct()
            .GroupBy(view => view.CategoryId)
            .Select(group => new { CategoryId = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);

        return categories.Sum(category => category.Count) >= PersonalizationThreshold
            ? categories.OrderByDescending(category => category.Count)
                .ThenBy(category => category.CategoryId)
                .Take(3).Select(category => category.CategoryId).ToArray()
            : [];
    }

    private async Task<List<VideoCardResponse>> RankHomeAsync(
        IQueryable<Video> candidates,
        Guid[] preferredCategories,
        DateTime now,
        int limit,
        CancellationToken cancellationToken)
    {
        var recent = now.AddDays(-7);
        var fresh = now.AddDays(-2);
        var ranked = candidates.Select(video => new
        {
            Video = video,
            RecentViews = video.Views.Count(view =>
                view.IsQualified && (view.QualifiedAt ?? view.ViewedAt) >= recent &&
                                    (view.QualifiedAt ?? view.ViewedAt) <= now),
            PublishedAt = video.PublishedAt ?? video.CreatedAt
        })
        .OrderByDescending(item =>
            (item.PublishedAt >= fresh ? 4 : item.PublishedAt >= recent ? 2 : 0) +
            6.0 * item.RecentViews / (5.0 + item.RecentViews) +
            3.0 * item.Video.ViewsCount / (100.0 + item.Video.ViewsCount))
        .ThenByDescending(item => item.PublishedAt)
        .ThenByDescending(item => item.Video.Id)
        .Select(item => item.Video);

        var popular = await ranked.Take(HomeRankingWindow).Select(CardProjection).ToListAsync(cancellationToken);
        List<VideoCardResponse> preferred = preferredCategories.Length == 0
            ? []
            : await ranked.Where(video => preferredCategories.Contains(video.CategoryId))
                .Take(HomeRankingWindow).Select(CardProjection).ToListAsync(cancellationToken);

        var representedAuthors = preferred.Concat(popular).Select(card => card.AuthorId).Distinct().ToArray();
        if (popular.Count == HomeRankingWindow && representedAuthors.Length < limit)
        {
            popular.AddRange(await ranked.Where(video => !representedAuthors.Contains(video.AuthorId))
                .Take(HomeRankingWindow).Select(CardProjection).ToListAsync(cancellationToken));
        }

        // Round-robin across authors while preserving rank within each author's queue.
        var queues = preferred.Concat(popular).DistinctBy(card => card.VideoId)
            .GroupBy(card => card.AuthorId).Select(group => new Queue<VideoCardResponse>(group));
        var authors = new Queue<Queue<VideoCardResponse>>(queues);
        var items = new List<VideoCardResponse>(limit);
        while (items.Count < limit && authors.TryDequeue(out var author))
        {
            items.Add(author.Dequeue());
            if (author.Count > 0) authors.Enqueue(author);
        }

        return items;
    }
}
