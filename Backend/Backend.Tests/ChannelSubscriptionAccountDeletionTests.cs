using System.Net;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static Backend.Tests.WatchTestSupport;

namespace Backend.Tests;

public class ChannelSubscriptionAccountDeletionTests
{
    [Fact]
    public async Task DeleteAccount_AnonymizesOutgoingHistoryAndRemovesHistoryForDeletedChannel()
    {
        await using var factory = new AuthApiFactory();
        using var client = CreateClient(factory);
        var deleted = await RegisterAsync(client, "subscriptiondeletion");
        var other = await RegisterAsync(client, "subscriptionsurvivor");
        var ownedChannel = await GetChannelIdAsync(client, deleted.AccessToken);
        var otherChannel = await GetChannelIdAsync(client, other.AccessToken);

        Assert.Equal(HttpStatusCode.OK, (await SendAuthorizedAsync(client, HttpMethod.Post,
            $"/api/channels/{otherChannel}/subscription", deleted.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAuthorizedAsync(client, HttpMethod.Post,
            $"/api/channels/{ownedChannel}/subscription", other.AccessToken)).StatusCode);

        using var response = await SendAuthorizedJsonAsync(client, HttpMethod.Delete, "/api/users/me/account",
            deleted.AccessToken, new { password = Password, confirmation = "DELETE" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.False(await db.Channels.AnyAsync(channel => channel.Id == ownedChannel));
        Assert.True(await db.Channels.AnyAsync(channel => channel.Id == otherChannel));
        Assert.Empty(await db.ChannelSubscriptions.ToListAsync());
        var events = await db.ChannelSubscriptionEvents.ToListAsync();
        Assert.Equal(2, events.Count);
        Assert.All(events, item =>
        {
            Assert.Null(item.UserId);
            Assert.Equal(otherChannel, item.ChannelId);
            Assert.Equal(DateTimeKind.Utc, item.CreatedAt.Kind);
        });
        Assert.Single(events, item => item.EventType == ChannelSubscriptionEventType.Subscribe);
        Assert.Single(events, item => item.EventType == ChannelSubscriptionEventType.Unsubscribe);
    }
}
