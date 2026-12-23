using Backend.Application.Studio;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Backend.Tests;

public sealed class StudioAnalyticsWorkspaceTests
{
    [Fact]
    public void ServerSideRankingAndAnalyticsAggregatesTranslateToPostgreSql()
    {
        using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql("Host=localhost;Database=translation_only").Options);
        var owner = Guid.NewGuid();
        var now = DateTime.UtcNow;
        var videos = db.Videos.Where(video => video.AuthorId == owner && video.PublishedAt != null);
        var rows = StudioPublicationAnalyticsQuery.Rows(db, videos, owner, now.AddDays(-28), now);
        var ranking = StudioPublicationAnalyticsQuery.Sort(rows.Where(item => item.ContentType == VideoContentType.Short), "watch")
            .Skip(12).Take(12).ToQueryString();
        Assert.Contains("LEFT JOIN", ranking);
        Assert.Contains("GROUP BY", ranking);
        Assert.Contains("LIMIT", ranking);
        Assert.Contains("GROUP BY", StudioPublicationAnalyticsQuery.Formats(rows).ToQueryString());
        Assert.Contains("GROUP BY", StudioReachService.Aggregate(db.FeedImpressions, now.AddDays(-7), now).ToQueryString());
        Assert.Contains("GROUP BY", StudioSubscriptionHistory.Daily(db.ChannelSubscriptionEvents, now.AddDays(-7), now).ToQueryString());
    }

    [Fact]
    public async Task PublicationRankingFiltersDraftsAndOtherChannelsAndKeepsTimestampsAligned()
    {
        await using var db = CreateContext();
        var owner = SeedOwner(db);
        var other = SeedOwner(db);
        var now = DateTime.UtcNow;
        var featured = AddVideo(db, owner, VideoContentType.Short, now.AddDays(-20));
        var empty = AddVideo(db, owner, VideoContentType.Short, now.AddDays(-10));
        var draft = AddVideo(db, owner, VideoContentType.Video, null);
        var foreign = AddVideo(db, other, VideoContentType.Video, now.AddDays(-20));
        db.AddRange(
            new VideoView { VideoId = featured.Id, IsQualified = true, QualifiedAt = now.AddDays(-2), WatchedSeconds = 36 },
            new VideoView { VideoId = featured.Id, IsQualified = true, QualifiedAt = now.AddDays(-8), WatchedSeconds = 27 },
            new VideoView { VideoId = featured.Id, IsQualified = false, WatchedSeconds = 10 },
            new VideoView { VideoId = draft.Id, IsQualified = true, QualifiedAt = now.AddDays(-1), WatchedSeconds = 60 },
            new VideoReaction { Id = Guid.NewGuid(), VideoId = featured.Id, UserId = owner.UserId, IsLike = true, CreatedAt = now.AddDays(-2) },
            new Comment { VideoId = featured.Id, AuthorId = owner.UserId, CreatedAt = now.AddDays(-1) });
        await db.SaveChangesAsync();

        var service = new StudioPublicationAnalyticsService(db);
        var result = (await service.ReadAsync(owner.UserId, "7", VideoContentType.Short, "watch", 1, 1, default)).Data!;
        Assert.Equal(2, result.TotalCount);
        var row = Assert.Single(result.Items);
        Assert.Equal(featured.Id, row.Id);
        Assert.Equal(1, row.Metrics.Views);
        Assert.Equal(36, row.Metrics.AverageWatchSeconds);
        Assert.Equal(1, row.Metrics.Likes);
        Assert.Equal(1, row.Metrics.Comments);
        Assert.Equal(1, result.Formats.Single(format => format.ContentType == VideoContentType.Short).Previous!.Views);

        var second = (await service.ReadAsync(owner.UserId, "7", VideoContentType.Short, "watch", 2, 1, default)).Data!;
        Assert.Equal(empty.Id, Assert.Single(second.Items).Id);
        Assert.Null(Assert.Single(second.Items).Metrics.AverageWatchSeconds);

        var detail = (await service.ReadPublicationAsync(owner.UserId, featured.Id, "7", default)).Data!;
        Assert.Equal(detail.Publication.Metrics.Views, detail.Points.Sum(point => point.Current.Views));
        Assert.Equal(detail.Previous!.WatchSeconds, detail.Points.Sum(point => point.Previous!.WatchSeconds));
        Assert.Null((await service.ReadPublicationAsync(owner.UserId, foreign.Id, "7", default)).Data);
        Assert.Null((await service.ReadPublicationAsync(owner.UserId, draft.Id, "7", default)).Data);
    }

    [Fact]
    public async Task AudienceDoesNotEstimateEarlierHistoryAndCountsResubscriptionsAsEvents()
    {
        await using var db = CreateContext();
        var owner = SeedOwner(db);
        var now = DateTime.UtcNow;
        var viewer = Guid.NewGuid();
        await db.SaveChangesAsync();
        var service = new StudioAudienceService(db);
        Assert.Null((await service.ReadAsync(owner.UserId, "7", default)).Data!.Current);

        db.AddRange(
            new ChannelSubscriptionEvent { Id = Guid.NewGuid(), ChannelId = owner.Id, UserId = viewer, EventType = ChannelSubscriptionEventType.Subscribe, CreatedAt = now.AddDays(-4) },
            new ChannelSubscriptionEvent { Id = Guid.NewGuid(), ChannelId = owner.Id, UserId = viewer, EventType = ChannelSubscriptionEventType.Unsubscribe, CreatedAt = now.AddDays(-3) },
            new ChannelSubscriptionEvent { Id = Guid.NewGuid(), ChannelId = owner.Id, UserId = viewer, EventType = ChannelSubscriptionEventType.Subscribe, CreatedAt = now.AddDays(-2) });
        await db.SaveChangesAsync();

        var unavailable = (await service.ReadAsync(owner.UserId, "7", default)).Data!;
        Assert.Null(unavailable.Current);
        Assert.Null(unavailable.Previous);
        var recorded = (await service.ReadAsync(owner.UserId, "all", default)).Data!;
        Assert.Equal(2, recorded.Current!.Subscriptions);
        Assert.Equal(1, recorded.Current.Unsubscriptions);
        Assert.Equal(recorded.Current.Net, recorded.Points.Sum(point => point.Current?.Net ?? 0));
    }

    [Fact]
    public async Task ReachUsesClicksOnTheSameImpressionsAndTheExclusiveCutoff()
    {
        await using var db = CreateContext();
        var owner = SeedOwner(db);
        var video = AddVideo(db, owner, VideoContentType.Video, DateTime.UtcNow.AddDays(-60));
        var now = DateTime.UtcNow;
        db.AddRange(
            new FeedImpression { Id = Guid.NewGuid(), VideoId = video.Id, CreatedAt = now.AddDays(-40) },
            new FeedImpression { Id = Guid.NewGuid(), VideoId = video.Id, CreatedAt = now.AddDays(-2), ClickedAt = now.AddDays(-1) },
            new FeedImpression { Id = Guid.NewGuid(), VideoId = video.Id, CreatedAt = now.AddDays(-8), ClickedAt = now.AddDays(-1) });
        await db.SaveChangesAsync();

        var reach = (await new StudioReachService(db).ReadAsync(owner.UserId, "7", default)).Data!;
        Assert.Equal(1, reach.Current!.Impressions);
        Assert.Equal(1, reach.Current.ClickThroughRate);
        Assert.Equal(1, reach.Previous!.Impressions);
        Assert.Equal(0, reach.Previous.Clicks);
    }

    private static ApplicationDbContext CreateContext() => new(new DbContextOptionsBuilder<ApplicationDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static Channel SeedOwner(ApplicationDbContext db)
    {
        var user = new User { Id = Guid.NewGuid(), CreatedAt = DateTime.UtcNow.AddYears(-1) };
        var channel = new Channel { UserId = user.Id };
        db.AddRange(user, channel);
        return channel;
    }

    private static Video AddVideo(ApplicationDbContext db, Channel channel, VideoContentType type, DateTime? published)
    {
        var video = new Video { Id = Guid.NewGuid(), AuthorId = channel.UserId, ChannelId = channel.Id,
            ContentType = type, PublishedAt = published, Status = VideoStatus.Ready };
        db.Videos.Add(video);
        return video;
    }
}
