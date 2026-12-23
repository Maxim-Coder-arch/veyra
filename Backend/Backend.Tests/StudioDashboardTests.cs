using Backend.Application.Studio;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Backend.Tests;

public sealed class StudioDashboardTests
{
    [Fact]
    public void ComparisonWindowsHaveEqualDurationAndAlignUtcDates()
    {
        var now = new DateTime(2026, 12, 23, 16, 5, 0, DateTimeKind.Utc);
        var range = StudioAnalyticsPeriod.Create("28", now, now.AddYears(-1));

        Assert.Equal(now.Date.AddDays(-27), range.From);
        Assert.Equal(now.AddDays(-28), range.PreviousUntil);
        Assert.Equal(range.Until - range.From, range.PreviousUntil!.Value - range.PreviousFrom!.Value);
        Assert.Null(StudioAnalyticsPeriod.Create("all", now, now.AddYears(-1)).PreviousFrom);
    }

    [Fact]
    public void DraftAndProcessingFiltersDoNotTreatPreviouslyPublishedPrivateVideosAsDrafts()
    {
        var now = DateTime.UtcNow;
        var previouslyPublished = new Video { Status = VideoStatus.Ready, Visibility = VideoVisibility.Private, PublishedAt = now.AddDays(-1) };
        var draft = new Video { Status = VideoStatus.Ready, Visibility = VideoVisibility.Private };
        var pending = new Video { Status = VideoStatus.Uploading, PublishedAt = now.AddDays(-1) };
        var failed = new Video { Status = VideoStatus.Failed };
        var videos = new[] { previouslyPublished, draft, pending, failed }.AsQueryable();

        Assert.Equal(draft, Assert.Single(StudioContentFilter.Apply(videos, "unpublished")));
        Assert.Equal(pending, Assert.Single(StudioContentFilter.Apply(videos, "processing")));
        Assert.Equal(failed, Assert.Single(StudioContentFilter.Apply(videos, "failed")));
        Assert.Equal(previouslyPublished, Assert.Single(StudioContentFilter.Published(videos, now)));
    }

    [Fact]
    public async Task DashboardLimitsCommentsAndPublicationsToTheOwnerAndUsesRealPublicationOrder()
    {
        await using var db = CreateContext();
        var now = DateTime.UtcNow;
        var owner = new User { Id = Guid.NewGuid(), CreatedAt = now.AddMonths(-3) };
        var stranger = new User { Id = Guid.NewGuid(), CreatedAt = now.AddMonths(-2) };
        var channel = new Channel { UserId = owner.Id };
        var otherChannel = new Channel { UserId = stranger.Id };
        var older = new Video { Id = Guid.NewGuid(), Title = "Earlier", AuthorId = owner.Id, ChannelId = channel.Id,
            Status = VideoStatus.Ready, PublishedAt = now.AddDays(-4), CreatedAt = now.AddDays(-5) };
        var newer = new Video { Id = Guid.NewGuid(), Title = "Latest", AuthorId = owner.Id, ChannelId = channel.Id,
            Status = VideoStatus.Ready, PublishedAt = now.AddDays(-1), CreatedAt = now.AddDays(-9) };
        var draft = new Video { Id = Guid.NewGuid(), AuthorId = owner.Id, ChannelId = channel.Id };
        var otherVideo = new Video { Id = Guid.NewGuid(), AuthorId = stranger.Id, ChannelId = otherChannel.Id,
            PublishedAt = now.AddHours(-1) };
        var comment = new Comment { VideoId = newer.Id, AuthorId = stranger.Id, Text = "Visible", CreatedAt = now.AddHours(-1) };
        var forbidden = new Comment { VideoId = otherVideo.Id, AuthorId = owner.Id, Text = "Another channel" };
        db.AddRange(owner, stranger, channel, otherChannel, older, newer, draft, otherVideo, comment, forbidden);
        await db.SaveChangesAsync();

        var content = (await new StudioContentService(db).ReadAsync(owner.Id, default)).Data!;
        Assert.Equal(new[] { newer.Id, older.Id }, content.Publications.Select(item => item.Id));
        Assert.Equal(draft.Id, Assert.Single(content.Buckets.Single(bucket => bucket.Filter == "unpublished").Items).Id);

        var comments = (await new StudioCommentsService(db).ReadAsync(owner.Id, 1, 5, forbidden.Id, default)).Data!;
        Assert.Equal(comment.Id, Assert.Single(comments.Items).Id);
        Assert.Null(comments.Focus);
    }

    private static ApplicationDbContext CreateContext() => new(new DbContextOptionsBuilder<ApplicationDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
}
