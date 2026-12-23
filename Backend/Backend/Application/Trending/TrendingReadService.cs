using System.Data;
using Backend.Application.Contracts.Trending;
using Backend.Application.Contracts.Videos;
using Backend.Application.Helpers;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Backend.Application.Trending;

public sealed class TrendingReadService(ApplicationDbContext db, IOptions<TrendingSettings> settings)
{
    private const int OverviewSize = 4;
    private const int OverviewShortsSize = 7;
    private const int CategoryVideoLimit = 2;
    private const int PageSize = 20;

    internal Task<TrendingOverviewResponse> OverviewAsync(TrendingPeriod period, CancellationToken cancellationToken) =>
        ReadAsync(async token =>
        {
            var snapshot = await FindSnapshotAsync(null, token);
            var asOfUtc = snapshot?.AsOfUtc ?? DateTime.UtcNow;
            return new TrendingOverviewResponse(period.Key, snapshot?.Id, asOfUtc,
                await PageAsync(period, TrendingType.Videos, snapshot, asOfUtc, 0, OverviewSize, token),
                await PageAsync(period, TrendingType.Shorts, snapshot, asOfUtc, 0, OverviewShortsSize, token),
                await PageAsync(period, TrendingType.Authors, snapshot, asOfUtc, 0, OverviewSize, token),
                await PageAsync(period, TrendingType.Categories, snapshot, asOfUtc, 0, OverviewSize, token));
        }, cancellationToken);

    internal Task<(TrendingPageResponse? Page, bool InvalidPosition)> GetPageAsync(
        TrendingPeriod period, TrendingType type, TrendingCursor? cursor, CancellationToken cancellationToken) =>
        ReadAsync<(TrendingPageResponse?, bool)>(async token =>
        {
            var snapshot = await FindSnapshotAsync(cursor?.SnapshotId, token);
            if (cursor is not null)
            {
                if (snapshot is null)
                {
                    return (null, false);
                }

                if (!await Entries(snapshot.Id, period, type).AnyAsync(row => row.Position == cursor.Position, token))
                {
                    return (null, true);
                }
            }

            return (await PageAsync(period, type, snapshot, snapshot?.AsOfUtc ?? DateTime.UtcNow,
                cursor?.Position ?? 0, PageSize, token), false);
        }, cancellationToken);

    private Task<TrendingSnapshot?> FindSnapshotAsync(Guid? id, CancellationToken cancellationToken)
    {
        var coverage = settings.Value.Coverage;
        var snapshots = db.TrendingSnapshots.AsNoTracking().Where(row =>
            row.ViewsAvailableSinceUtc == coverage.ViewsSinceUtc &&
            row.SubscriptionsAvailableSinceUtc == coverage.SubscriptionsSinceUtc);
        return id is { } snapshotId
            ? snapshots.FirstOrDefaultAsync(row => row.Id == snapshotId, cancellationToken)
            : snapshots.OrderByDescending(row => row.AsOfUtc).FirstOrDefaultAsync(cancellationToken);
    }

    private IQueryable<TrendingEntry> Entries(Guid snapshotId, TrendingPeriod period, TrendingType type) =>
        db.TrendingEntries.AsNoTracking().Where(row =>
            row.SnapshotId == snapshotId && row.PeriodHours == period.Hours && row.Type == type);

    private async Task<TrendingPageResponse> PageAsync(
        TrendingPeriod period, TrendingType type, TrendingSnapshot? snapshot, DateTime asOfUtc,
        int position, int size, CancellationToken cancellationToken)
    {
        var coverage = settings.Value.Coverage.For(period, type == TrendingType.Authors);
        var typeName = type.ToString().ToLowerInvariant();
        if (snapshot is null || !coverage.IsReady(asOfUtc))
        {
            return new(period.Key, typeName, "warming_up", snapshot?.Id, asOfUtc,
                coverage.AvailableSinceUtc, coverage.ReadyAtUtc, [], null, false);
        }

        // Match the publisher's guest-access checks, using today's visibility and associations.
        var now = DateTime.UtcNow;
        var publicVideos = db.Videos.AsNoTracking().Where(video =>
            video.Status == VideoStatus.Ready && video.Visibility == VideoVisibility.Public &&
            (video.PublishedAt ?? video.CreatedAt) <= now &&
            video.Author != null && video.Author.Status == UserStatus.Active && (video.Author.PrivacySettings == null || video.Author.PrivacySettings.IsProfilePublic) &&
            video.Channel != null && video.Channel.User != null && video.Channel.User.Status == UserStatus.Active &&
            (video.Channel.User.PrivacySettings == null || video.Channel.User.PrivacySettings.IsProfilePublic));
        var publicChannels = db.Channels.AsNoTracking().Where(channel =>
            channel.User != null && channel.User.Status == UserStatus.Active && (channel.User.PrivacySettings == null ||
                (channel.User.PrivacySettings.IsProfilePublic && channel.User.PrivacySettings.IsDiscoverable)) &&
            publicVideos.Any(video => video.ChannelId == channel.Id));
        var discoverableVideos = publicVideos.Where(video =>
            (video.Author!.PrivacySettings == null || video.Author.PrivacySettings.IsDiscoverable) &&
            (video.Channel!.User!.PrivacySettings == null || video.Channel.User.PrivacySettings.IsDiscoverable));
        var publicCategories = db.Categories.AsNoTracking().Where(category =>
            discoverableVideos.Any(video => video.CategoryId == category.Id));
        var contentType = type == TrendingType.Shorts ? VideoContentType.Short : VideoContentType.Video;
        var publicCards = publicVideos.Select(VideoFeedHelper.CardProjection);
        var videosOfType = discoverableVideos.Where(video => video.ContentType == contentType);

        var visibleIds = type switch
        {
            TrendingType.Authors => publicChannels.Select(channel => channel.Id),
            TrendingType.Categories => publicCategories.Select(category => category.Id),
            _ => videosOfType.Select(video => video.Id)
        };
        var rows = await Entries(snapshot.Id, period, type)
            .Where(item => item.Position > position && visibleIds.Contains(item.EntityId))
            .OrderBy(item => item.Position).Take(size + 1).ToListAsync(cancellationToken);
        var hasMore = rows.Count > size;
        if (hasMore)
        {
            rows.RemoveAt(size);
        }

        var ids = rows.Select(row => row.EntityId).ToArray();
        var cards = new Dictionary<Guid, VideoCardResponse>();
        var channels = new Dictionary<Guid, TrendingChannelResponse>();
        var categories = new Dictionary<Guid, TrendingCategoryResponse>();
        if (ids.Length > 0)
        {
            switch (type)
            {
                case TrendingType.Authors:
                    channels = await publicChannels.Where(channel => ids.Contains(channel.Id))
                        .Select(channel => new TrendingChannelResponse(
                            channel.Id, channel.Name, channel.Slug, channel.AvatarUrl, channel.BannerUrl,
                            channel.Subscriptions.LongCount(),
                            publicCards.Where(card => card.ChannelId == channel.Id)
                                .OrderByDescending(card => card.PublishedAt).ThenByDescending(card => card.VideoId)
                                .FirstOrDefault()))
                        .ToDictionaryAsync(channel => channel.Id, cancellationToken);
                    break;
                case TrendingType.Categories:
                    // Keep the published ranking and apply the current category and guest visibility before taking two.
                    var rankedVideos = from entry in Entries(snapshot.Id, period, TrendingType.Videos)
                                       join card in discoverableVideos.Where(video => video.ContentType == VideoContentType.Video)
                                           .Select(VideoFeedHelper.CardProjection)
                                           on entry.EntityId equals card.VideoId
                                       select new { entry.Position, Card = card };
                    categories = await publicCategories.Where(category => ids.Contains(category.Id))
                        .Select(category => new TrendingCategoryResponse(category.Id, category.Name,
                            rankedVideos.Where(video => video.Card.CategoryId == category.Id)
                                .OrderBy(video => video.Position).Take(CategoryVideoLimit)
                                .Select(video => video.Card).ToList()))
                        .ToDictionaryAsync(category => category.Id, cancellationToken);
                    break;
                default:
                    cards = await videosOfType.Where(video => ids.Contains(video.Id))
                        .Select(VideoFeedHelper.CardProjection).ToDictionaryAsync(card => card.VideoId, cancellationToken);
                    break;
            }
        }

        var items = rows.Select(row => new TrendingItemResponse(
            row.EntityId, row.Position, row.Score, row.CurrentViews, row.PreviousViews,
            row.Commenters, row.RepeatSignal, row.NetSubscribers, row.StartingSubscribers, row.ActivePublications,
            cards.GetValueOrDefault(row.EntityId), channels.GetValueOrDefault(row.EntityId),
            categories.GetValueOrDefault(row.EntityId))).ToArray();
        return new(period.Key, typeName, "ready", snapshot.Id, asOfUtc,
            coverage.AvailableSinceUtc, coverage.ReadyAtUtc, items,
            hasMore ? TrendingCursor.Encode(snapshot.Id, rows[^1].Position, period, type) : null, hasMore);
    }

    private Task<T> ReadAsync<T>(Func<CancellationToken, Task<T>> read, CancellationToken cancellationToken) =>
        db.Database.CreateExecutionStrategy().ExecuteAsync(async token =>
        {
            // Keep selection, live privacy checks and card hydration on one MVCC snapshot.
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, token);
            var result = await read(token);
            await transaction.CommitAsync(token);
            return result;
        }, cancellationToken);
}
