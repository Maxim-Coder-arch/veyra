using Backend.Application.Contracts.Videos;
using Backend.Application.Helpers;
using Backend.Application.Studio;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Backend.Tests;

public sealed class StudioContentManagementTests
{
    [Fact]
    public void ListFiltersAndOrderingTranslateWithNpgsqlWithoutConnecting()
    {
        using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql("Host=localhost;Database=translation_only").Options);
        var videos = VideoHelper.OwnedVideos(db, Guid.NewGuid());
        var sql = StudioVideoListQuery.Sort(StudioVideoListQuery.Filter(videos, "север_%",
            Guid.NewGuid(), VideoContentType.Short, VideoVisibility.Private, "published", DateTime.UtcNow),
            "published_desc").Skip(12).Take(12).ToQueryString();
        Assert.Contains("lower(", sql);
        Assert.Contains("PublishedAt", sql);
        Assert.Contains("Channels", sql);
        Assert.Contains("LIMIT", sql);
        Assert.Contains("OFFSET", sql);
    }

    [Fact]
    public async Task FiltersAreAppliedBeforePaginationAndOnlyIncludeTheOwnersChannel()
    {
        await using var factory = new AuthApiFactory();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var service = scope.ServiceProvider.GetRequiredService<VideoHelper>();
        var owner = new User { Id = Guid.NewGuid() };
        var other = new User { Id = Guid.NewGuid() };
        var channel = new Channel { UserId = owner.Id };
        var external = new Channel { UserId = other.Id };
        var category = new Category { Id = Guid.NewGuid(), Name = "Category" };
        var now = DateTime.UtcNow;
        Video Short(string title, long views, Guid channelId) => new()
        {
            Id = Guid.NewGuid(), Title = title, ViewsCount = views, AuthorId = owner.Id, ChannelId = channelId,
            CategoryId = category.Id, Status = VideoStatus.Ready, ContentType = VideoContentType.Short,
            Visibility = VideoVisibility.Private, PublishedAt = now.AddDays(-1), CreatedAt = now.AddDays(-2)
        };

        var first = Short("Край СЕВЕР_%", 20, channel.Id);
        var second = Short("Север_% днём", 10, channel.Id);
        var mismatch = Short("Север_%", 100, external.Id);
        var notMatching = Short("Север произвольный", 100, channel.Id);
        var unpublished = Short("Север_% черновик", 100, channel.Id);
        unpublished.PublishedAt = null;
        db.AddRange(owner, other, channel, external, category, first, second, mismatch, notMatching, unpublished);
        await db.SaveChangesAsync();

        var list = (await service.GetMyAsync(owner.Id, int.MaxValue, 1, category.Id, "views_desc",
            search: " СЕВЕР_% ", contentType: VideoContentType.Short, visibility: VideoVisibility.Private, status: "published")).Data!;
        Assert.Equal(2, list.Page);
        Assert.Equal(2, list.TotalCount);
        Assert.Equal(second.Id, Assert.Single(list.Items).Id);
        Assert.Null((await service.GetMyByIdAsync(owner.Id, mismatch.Id)).Data);
    }

    [Fact]
    public async Task PublishingDoesNotEditMetadataAndStaleOrForeignChangesFail()
    {
        await using var factory = new AuthApiFactory();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var service = scope.ServiceProvider.GetRequiredService<VideoHelper>();
        var user = new User { Id = Guid.NewGuid() };
        var channel = new Channel { UserId = user.Id };
        var category = new Category { Id = Guid.NewGuid(), Name = "Category" };
        var video = new Video { Id = Guid.NewGuid(), AuthorId = user.Id, ChannelId = channel.Id, CategoryId = category.Id,
            Title = "Original", Status = VideoStatus.Uploading, Visibility = VideoVisibility.Private };
        db.AddRange(user, channel, category, video);
        await db.SaveChangesAsync();

        var publish = new UpdateVideoVisibilityRequest(VideoVisibility.Unlisted, VideoVisibility.Private);
        Assert.False((await service.UpdateVisibilityAsync(user.Id, video.Id, publish, default)).IsSuccess);
        Assert.False((await service.DeleteMyAsync(user.Id, video.Id)).IsSuccess);

        video.Status = VideoStatus.Ready;
        await db.SaveChangesAsync();
        Assert.False((await service.UpdateVisibilityAsync(Guid.NewGuid(), video.Id, publish, default)).IsSuccess);
        var published = (await service.UpdateVisibilityAsync(user.Id, video.Id, publish, default)).Data!;
        Assert.Equal("Original", published.Title);
        Assert.NotNull(published.PublishedAt);

        var stale = new UpdateVideoRequest
        {
            Title = "New title", CategoryId = category.Id,
            Expected = new VideoMetadataSnapshot("Original", "", category.Id, VideoVisibility.Private)
        };
        Assert.False((await service.UpdateMyAsync(user.Id, video.Id, stale)).IsSuccess);
        Assert.Equal("Original", video.Title);

        var privateAgain = new UpdateVideoVisibilityRequest(VideoVisibility.Private, VideoVisibility.Unlisted);
        var hidden = (await service.UpdateVisibilityAsync(user.Id, video.Id, privateAgain, default)).Data!;
        Assert.Equal(published.PublishedAt, hidden.PublishedAt);
        Assert.True((await service.DeleteMyAsync(user.Id, video.Id)).IsSuccess);
        Assert.Null((await service.GetMyByIdAsync(user.Id, video.Id)).Data);
    }
}
