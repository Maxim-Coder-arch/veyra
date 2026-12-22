using System.Net;
using System.Text.Json;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static Backend.Tests.WatchTestSupport;

namespace Backend.Tests;

public class ChannelSubscriptionsFlowTests
{
    [Fact]
    public async Task Subscription_SubscribeIdempotentUnsubscribe_AndCounts()
    {
        await using var factory = new AuthApiFactory();
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "subowner", "subowner@example.com");
        var first = await RegisterAsync(client, "subfirst", "subfirst@example.com");
        var second = await RegisterAsync(client, "subsecond", "subsecond@example.com");
        var channelId = await GetChannelIdAsync(client, owner.AccessToken);

        // 401 без авторизации.
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync(
            $"/api/channels/{channelId}/subscription", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.DeleteAsync(
            $"/api/channels/{channelId}/subscription")).StatusCode);

        // Подписка идемпотентна.
        var subscribe = await SendAuthorizedAsync(
            client, HttpMethod.Post, $"/api/channels/{channelId}/subscription", first.AccessToken);
        Assert.Equal(HttpStatusCode.OK, subscribe.StatusCode);
        var subscribed = await ReadJsonAsync(subscribe);
        Assert.Equal(channelId, subscribed.GetProperty("channelId").GetGuid());
        Assert.True(subscribed.GetProperty("isSubscribed").GetBoolean());
        Assert.Equal(1, subscribed.GetProperty("subscribersCount").GetInt32());

        var subscribeAgain = await SendAuthorizedAsync(
            client, HttpMethod.Post, $"/api/channels/{channelId}/subscription", first.AccessToken);
        Assert.Equal(HttpStatusCode.OK, subscribeAgain.StatusCode);
        Assert.Equal(1, (await ReadJsonAsync(subscribeAgain)).GetProperty("subscribersCount").GetInt32());

        var secondSubscribe = await SendAuthorizedAsync(
            client, HttpMethod.Post, $"/api/channels/{channelId}/subscription", second.AccessToken);
        Assert.Equal(HttpStatusCode.OK, secondSubscribe.StatusCode);
        Assert.Equal(2, (await ReadJsonAsync(secondSubscribe)).GetProperty("subscribersCount").GetInt32());

        // Отписка идемпотентна.
        var unsubscribe = await SendAuthorizedAsync(
            client, HttpMethod.Delete, $"/api/channels/{channelId}/subscription", first.AccessToken);
        Assert.Equal(HttpStatusCode.OK, unsubscribe.StatusCode);
        var unsubscribed = await ReadJsonAsync(unsubscribe);
        Assert.False(unsubscribed.GetProperty("isSubscribed").GetBoolean());
        Assert.Equal(1, unsubscribed.GetProperty("subscribersCount").GetInt32());

        var unsubscribeAgain = await SendAuthorizedAsync(
            client, HttpMethod.Delete, $"/api/channels/{channelId}/subscription", first.AccessToken);
        Assert.Equal(HttpStatusCode.OK, unsubscribeAgain.StatusCode);
        Assert.Equal(1, (await ReadJsonAsync(unsubscribeAgain)).GetProperty("subscribersCount").GetInt32());

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            Assert.Equal(1, await db.ChannelSubscriptions.CountAsync(s => s.ChannelId == channelId));
            Assert.True(await db.ChannelSubscriptions.AnyAsync(s => s.ChannelId == channelId && s.UserId == second.UserId));
            var events = await db.ChannelSubscriptionEvents.Where(item => item.ChannelId == channelId).ToListAsync();
            Assert.Equal(3, events.Count);
            Assert.Single(events, item => item.UserId == first.UserId && item.EventType == ChannelSubscriptionEventType.Subscribe);
            Assert.Single(events, item => item.UserId == first.UserId && item.EventType == ChannelSubscriptionEventType.Unsubscribe);
            Assert.Single(events, item => item.UserId == second.UserId && item.EventType == ChannelSubscriptionEventType.Subscribe);
            Assert.All(events, item => Assert.Equal(DateTimeKind.Utc, item.CreatedAt.Kind));
        }
    }

    [Fact]
    public async Task Subscription_RejectsOwnChannelUnknownAndHidden()
    {
        await using var factory = new AuthApiFactory();
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "sub2owner", "sub2owner@example.com");
        var viewer = await RegisterAsync(client, "sub2viewer", "sub2viewer@example.com");
        var channelId = await GetChannelIdAsync(client, owner.AccessToken);

        // Свой канал — запрещено.
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAuthorizedAsync(
            client, HttpMethod.Post, $"/api/channels/{channelId}/subscription", owner.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAuthorizedAsync(
            client, HttpMethod.Delete, $"/api/channels/{channelId}/subscription", owner.AccessToken)).StatusCode);

        // Несуществующий канал.
        Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedAsync(
            client, HttpMethod.Post, $"/api/channels/{Guid.NewGuid()}/subscription", viewer.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedAsync(
            client, HttpMethod.Delete, $"/api/channels/{Guid.NewGuid()}/subscription", viewer.AccessToken)).StatusCode);

        // Скрытый профиль владельца канала неотличим от несуществующего.
        var hide = await SendAuthorizedJsonAsync(
            client, HttpMethod.Put, "/api/users/me/privacy", owner.AccessToken, new { isProfilePublic = false });
        Assert.Equal(HttpStatusCode.OK, hide.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedAsync(
            client, HttpMethod.Post, $"/api/channels/{channelId}/subscription", viewer.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAuthorizedAsync(
            client, HttpMethod.Delete, $"/api/channels/{channelId}/subscription", viewer.AccessToken)).StatusCode);
    }

    [Fact]
    public async Task Subscription_IsReflectedInWatchPage()
    {
        await using var factory = new AuthApiFactory();
        using var client = CreateClient(factory);

        var owner = await RegisterAsync(client, "sub3owner", "sub3owner@example.com");
        var viewer = await RegisterAsync(client, "sub3viewer", "sub3viewer@example.com");
        var categoryId = await CreateCategoryAsync(factory, "Subscription category");
        var videoId = await TestVideoSeeder.SeedVideoAsync(factory, owner.UserId, categoryId);
        var channelId = await GetChannelIdAsync(client, owner.AccessToken);

        var before = await GetJsonAsync(client, $"/api/videos/{videoId}/watch", viewer.AccessToken);
        Assert.False(before.GetProperty("channel").GetProperty("isSubscribedByCurrentUser").GetBoolean());
        Assert.Equal(0, before.GetProperty("channel").GetProperty("subscribersCount").GetInt32());

        Assert.Equal(HttpStatusCode.OK, (await SendAuthorizedAsync(
            client, HttpMethod.Post, $"/api/channels/{channelId}/subscription", viewer.AccessToken)).StatusCode);

        var after = await GetJsonAsync(client, $"/api/videos/{videoId}/watch", viewer.AccessToken);
        Assert.True(after.GetProperty("channel").GetProperty("isSubscribedByCurrentUser").GetBoolean());
        Assert.Equal(1, after.GetProperty("channel").GetProperty("subscribersCount").GetInt32());

        var anonymous = await GetJsonAsync(client, $"/api/videos/{videoId}/watch", null);
        Assert.False(anonymous.GetProperty("channel").GetProperty("isSubscribedByCurrentUser").GetBoolean());
        Assert.Equal(1, anonymous.GetProperty("channel").GetProperty("subscribersCount").GetInt32());
    }
}
