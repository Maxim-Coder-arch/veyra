using System.Net;
using System.Text.Json;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static Backend.Tests.WatchTestSupport;

namespace Backend.Tests;

public class VideoWatchFlowTests
{
    [Fact]
    public async Task WatchPage_ReturnsVideoChannelReactionsAndCommentsCount()
    {
        await using var factory = new AuthApiFactory();
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "watchpageowner", "watchpageowner@example.com");
        var viewer = await RegisterAsync(client, "watchpageviewer", "watchpageviewer@example.com");
        var other = await RegisterAsync(client, "watchpageother", "watchpageother@example.com");
        var categoryId = await CreateCategoryAsync(factory, "Watch page category");

        var created = new DateTime(2026, 3, 1, 10, 0, 0, DateTimeKind.Utc);
        var videoId = await TestVideoSeeder.SeedVideoAsync(
            factory,
            owner.UserId,
            categoryId,
            title: "Watch title",
            description: "Watch description",
            thumbnailUrl: "https://example.com/thumb.jpg",
            createdAt: created,
            durationSeconds: 300);

        var channelId = await GetChannelIdAsync(client, owner.AccessToken);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var seededVideo = await db.Videos.SingleAsync(v => v.Id == videoId);
            seededVideo.PublishedAt = null;
            seededVideo.ViewsCount = 42;
            var seededChannel = await db.Channels.SingleAsync(c => c.Id == channelId);
            seededChannel.Description = "Channel description";
            seededChannel.AvatarUrl = $"/api/channel/{channelId}/avatar?v=1";
            await db.SaveChangesAsync();
        }

        await AddVideoReactionAsync(factory, videoId, viewer.UserId, isLike: true);
        await AddVideoReactionAsync(factory, videoId, other.UserId, isLike: false);

        var rootId = await CreateCommentAsync(client, viewer.AccessToken, videoId, "root");
        await CreateReplyAsync(client, owner.AccessToken, rootId, "reply");
        await AddCommentAsync(factory, viewer.UserId, videoId, "deleted root", createdAt: created, isDeleted: true);

        var subscribe = await SendAuthorizedAsync(
            client, HttpMethod.Post, $"/api/channels/{channelId}/subscription", viewer.AccessToken);
        Assert.Equal(HttpStatusCode.OK, subscribe.StatusCode);

        // Аноним: currentUserReaction и isSubscribedByCurrentUser — false/null.
        var anonymous = await GetJsonAsync(client, $"/api/videos/{videoId}/watch", null);
        var video = anonymous.GetProperty("video");
        Assert.Equal(videoId, video.GetProperty("videoId").GetGuid());
        Assert.Equal("Watch title", video.GetProperty("title").GetString());
        Assert.Equal("Watch description", video.GetProperty("description").GetString());
        Assert.Equal("https://example.com/thumb.jpg", video.GetProperty("thumbnailUrl").GetString());
        Assert.Equal(300, video.GetProperty("durationSeconds").GetInt32());
        Assert.Equal(created, video.GetProperty("publishedAt").GetDateTime());
        Assert.Equal(42, video.GetProperty("viewsCount").GetInt64());
        Assert.Equal(
            VideoContentType.Video,
            Enum.Parse<VideoContentType>(video.GetProperty("contentType").GetString()!, ignoreCase: true));
        Assert.Equal(categoryId, video.GetProperty("categoryId").GetGuid());
        Assert.Equal("Watch page category", video.GetProperty("categoryName").GetString());

        var channel = anonymous.GetProperty("channel");
        Assert.Equal(channelId, channel.GetProperty("channelId").GetGuid());
        Assert.Equal("watchpageowner", channel.GetProperty("channelName").GetString());
        Assert.Equal("watchpageowner", channel.GetProperty("channelSlug").GetString());
        Assert.Equal($"/api/channel/{channelId}/avatar?v=1", channel.GetProperty("channelAvatarUrl").GetString());
        Assert.Equal("Channel description", channel.GetProperty("channelDescription").GetString());
        Assert.Equal(1, channel.GetProperty("subscribersCount").GetInt32());
        Assert.False(channel.GetProperty("isSubscribedByCurrentUser").GetBoolean());

        Assert.Equal(1, anonymous.GetProperty("likesCount").GetInt32());
        Assert.Equal(1, anonymous.GetProperty("dislikesCount").GetInt32());
        Assert.Equal(JsonValueKind.Null, anonymous.GetProperty("currentUserReaction").ValueKind);
        // Удалённый комментарий не считается: root + reply = 2.
        Assert.Equal(2, anonymous.GetProperty("commentsCount").GetInt32());

        var viewerView = await GetJsonAsync(client, $"/api/videos/{videoId}/watch", viewer.AccessToken);
        Assert.True(viewerView.GetProperty("currentUserReaction").GetBoolean());
        Assert.True(viewerView.GetProperty("channel").GetProperty("isSubscribedByCurrentUser").GetBoolean());

        var otherView = await GetJsonAsync(client, $"/api/videos/{videoId}/watch", other.AccessToken);
        Assert.False(otherView.GetProperty("currentUserReaction").GetBoolean());
        Assert.False(otherView.GetProperty("channel").GetProperty("isSubscribedByCurrentUser").GetBoolean());

        // В ответе нет S3-ключей, исходного URL и playback-данных.
        var forbidden = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "videoUrl", "originalFileKey", "customThumbnailKey", "generatedThumbnailKey",
            "thumbnailKey", "playback", "playbackSessionId", "variants", "status", "visibility"
        };
        var propertyNames = new List<string>();
        CollectPropertyNames(anonymous, propertyNames);
        Assert.DoesNotContain(propertyNames, forbidden.Contains);

        // Пользовательская обложка отдаётся через защищённый маршрут, ключ не раскрывается.
        var thumbVideoId = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId, title: "Custom thumb");
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var thumbVideo = await db.Videos.SingleAsync(v => v.Id == thumbVideoId);
            thumbVideo.CustomThumbnailKey = "videos/secret-custom-key.jpg";
            await db.SaveChangesAsync();
        }

        var thumbWatch = await GetJsonAsync(client, $"/api/videos/{thumbVideoId}/watch", null);
        Assert.Equal($"/api/videos/{thumbVideoId}/thumbnail",
            thumbWatch.GetProperty("video").GetProperty("thumbnailUrl").GetString());
        Assert.DoesNotContain("secret-custom-key", thumbWatch.GetRawText());
    }

    [Fact]
    public async Task WatchPage_RespectsAccess()
    {
        await using var factory = new AuthApiFactory();
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "watchaccessowner", "watchaccessowner@example.com");
        var viewer = await RegisterAsync(client, "watchaccessviewer", "watchaccessviewer@example.com");
        var categoryId = await CreateCategoryAsync(factory, "Watch access category");

        var publicReady = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId);
        var unlistedReady = await TestVideoSeeder.SeedVideoAsync(
            factory, owner.UserId, categoryId, visibility: VideoVisibility.Unlisted);
        var privateReady = await TestVideoSeeder.SeedVideoAsync(
            factory, owner.UserId, categoryId, visibility: VideoVisibility.Private);
        var processingPublic = await TestVideoSeeder.SeedVideoAsync(
            factory, owner.UserId, categoryId, status: VideoStatus.Processing, visibility: VideoVisibility.Public);
        var failedPublic = await TestVideoSeeder.SeedVideoAsync(
            factory, owner.UserId, categoryId, status: VideoStatus.Failed, visibility: VideoVisibility.Public);

        foreach (var videoId in new[] { publicReady, unlistedReady })
        {
            Assert.Equal(HttpStatusCode.OK, (await SendAuthorizedAsync(
                client, HttpMethod.Get, $"/api/videos/{videoId}/watch", null)).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await SendAuthorizedAsync(
                client, HttpMethod.Get, $"/api/videos/{videoId}/watch", viewer.AccessToken)).StatusCode);
        }

        foreach (var videoId in new[] { privateReady, processingPublic, failedPublic })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedAsync(
                client, HttpMethod.Get, $"/api/videos/{videoId}/watch", null)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedAsync(
                client, HttpMethod.Get, $"/api/videos/{videoId}/watch", viewer.AccessToken)).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await SendAuthorizedAsync(
                client, HttpMethod.Get, $"/api/videos/{videoId}/watch", owner.AccessToken)).StatusCode);
        }

        Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedAsync(
            client, HttpMethod.Get, $"/api/videos/{Guid.NewGuid()}/watch", null)).StatusCode);

        // Скрытый профиль автора скрывает видео от чужих, владелец по-прежнему видит.
        var hide = await SendAuthorizedJsonAsync(
            client, HttpMethod.Put, "/api/users/me/privacy", owner.AccessToken, new { isProfilePublic = false });
        Assert.Equal(HttpStatusCode.OK, hide.StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedAsync(
            client, HttpMethod.Get, $"/api/videos/{publicReady}/watch", viewer.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedAsync(
            client, HttpMethod.Get, $"/api/videos/{unlistedReady}/watch", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAuthorizedAsync(
            client, HttpMethod.Get, $"/api/videos/{publicReady}/watch", owner.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAuthorizedAsync(
            client, HttpMethod.Get, $"/api/videos/{privateReady}/watch", owner.AccessToken)).StatusCode);
    }

    private static void CollectPropertyNames(JsonElement element, List<string> names)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var property in element.EnumerateObject())
                {
                    names.Add(property.Name);
                    CollectPropertyNames(property.Value, names);
                }

                break;
            case JsonValueKind.Array:
                foreach (var item in element.EnumerateArray())
                {
                    CollectPropertyNames(item, names);
                }

                break;
        }
    }
}
