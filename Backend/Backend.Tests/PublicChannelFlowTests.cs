using System.Net;
using System.Text.Json;
using Backend.Domain.Enums;
using Xunit;
using static Backend.Tests.WatchTestSupport;

namespace Backend.Tests;

public class PublicChannelFlowTests
{
    [Fact]
    public async Task ChannelFeed_PaginatesOnlyPublicReadyPublicationsOfTheRequestedTypeAndChannel()
    {
        await using var factory = new AuthApiFactory();
        using var client = CreateClient(factory);
        var owner = await RegisterAsync(client, "publicchannelowner");
        var other = await RegisterAsync(client, "publicchannelother");
        var channelId = await GetChannelIdAsync(client, owner.AccessToken);
        var category = await CreateCategoryAsync(factory, "Channel publications");
        var now = new DateTime(2026, 12, 18, 12, 0, 0, DateTimeKind.Utc);

        var firstVideo = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, category, createdAt: now);
        var secondVideo = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, category, createdAt: now.AddMinutes(-1));
        var shortId = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, category,
            contentType: VideoContentType.Short, createdAt: now.AddMinutes(1));
        await TestVideoSeeder.SeedVideoAsync(factory, other.UserId, category, createdAt: now.AddMinutes(2));
        await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, category,
            visibility: VideoVisibility.Unlisted, createdAt: now.AddMinutes(3));
        await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, category,
            visibility: VideoVisibility.Private, createdAt: now.AddMinutes(4));
        await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, category,
            status: VideoStatus.Processing, createdAt: now.AddMinutes(5));

        var channel = await GetJsonAsync(client, $"/api/channel/{channelId}", null);
        Assert.Equal(owner.UserId, channel.GetProperty("userId").GetGuid());
        Assert.NotEqual(owner.UserId, channelId);
        Assert.Equal(3, channel.GetProperty("videosCount").GetInt32());
        var user = await GetJsonAsync(client, $"/api/user/{owner.UserId}", null);
        Assert.False(user.TryGetProperty("email", out _));
        Assert.False(user.TryGetProperty("privacySettings", out _));
        Assert.Equal("publicchannelowner", user.GetProperty("username").GetString());

        var path = $"/api/videos?channelId={channelId}&contentType=Video&limit=1";
        var first = await GetJsonAsync(client, path, null);
        AssertSingleVideo(first, firstVideo, channelId);
        Assert.True(first.GetProperty("hasMore").GetBoolean());
        var cursor = Uri.EscapeDataString(first.GetProperty("nextCursor").GetString()!);
        var session = first.GetProperty("feedSessionId").GetGuid();
        var next = await GetJsonAsync(client, $"{path}&cursor={cursor}&feedSessionId={session}", null);
        AssertSingleVideo(next, secondVideo, channelId);
        Assert.Equal(session, next.GetProperty("feedSessionId").GetGuid());
        Assert.False(next.GetProperty("hasMore").GetBoolean());

        var shorts = await GetJsonAsync(client, $"/api/videos?channelId={channelId}&contentType=Short", null);
        AssertSingleVideo(shorts, shortId, channelId);
    }

    [Fact]
    public async Task PublicChannel_UsesExistingPrivacyRulesAndOnlyReportsViewerSubscription()
    {
        await using var factory = new AuthApiFactory();
        using var client = CreateClient(factory);
        var owner = await RegisterAsync(client, "channelprivacyowner");
        var viewer = await RegisterAsync(client, "channelprivacyviewer");
        var channelId = await GetChannelIdAsync(client, owner.AccessToken);
        var channelPath = $"/api/channel/{channelId}";
        var videosPath = $"/api/videos?channelId={channelId}";

        Assert.Equal(HttpStatusCode.OK, (await SendAuthorizedAsync(client, HttpMethod.Post,
            $"/api/channels/{channelId}/subscription", viewer.AccessToken)).StatusCode);

        var subscribed = await GetJsonAsync(client, channelPath, viewer.AccessToken);
        Assert.True(subscribed.GetProperty("isSubscribedByCurrentUser").GetBoolean());
        var guest = await GetJsonAsync(client, channelPath, null);
        Assert.False(guest.GetProperty("isSubscribedByCurrentUser").GetBoolean());
        Assert.Equal(1, guest.GetProperty("subscribersCount").GetInt32());

        Assert.Equal(HttpStatusCode.OK, (await SendAuthorizedJsonAsync(client, HttpMethod.Put,
            "/api/users/me/privacy", owner.AccessToken, new { isDiscoverable = false })).StatusCode);
        await GetJsonAsync(client, channelPath, null);
        await GetJsonAsync(client, videosPath, null);

        Assert.Equal(HttpStatusCode.OK, (await SendAuthorizedJsonAsync(client, HttpMethod.Put,
            "/api/users/me/privacy", owner.AccessToken, new { isProfilePublic = false })).StatusCode);
        foreach (var token in new[] { null, viewer.AccessToken })
        {
            foreach (var path in new[] { channelPath, videosPath, $"/api/user/{owner.UserId}" })
            {
                Assert.Equal(HttpStatusCode.NotFound,
                    (await SendAuthorizedAsync(client, HttpMethod.Get, path, token)).StatusCode);
            }
        }

        Assert.False((await GetJsonAsync(client, channelPath, owner.AccessToken))
            .GetProperty("isSubscribedByCurrentUser").GetBoolean());
        await GetJsonAsync(client, videosPath, owner.AccessToken);
    }

    private static void AssertSingleVideo(JsonElement page, Guid videoId, Guid channelId)
    {
        var video = Assert.Single(page.GetProperty("items").EnumerateArray()).GetProperty("video");
        Assert.Equal(videoId, video.GetProperty("videoId").GetGuid());
        Assert.Equal(channelId, video.GetProperty("channelId").GetGuid());
    }
}
