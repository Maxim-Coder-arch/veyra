using Backend.Application.Helpers;
using Backend.Domain.Entities;
using Backend.Infrastructure.Persistence;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;
using static Backend.Tests.WatchTestSupport;

namespace Backend.Tests;

public class ChannelSubscriptionAtomicityTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RejectedEventSave_DoesNotChangeActiveSubscription(bool subscribe)
    {
        await using var baseFactory = new AuthApiFactory();
        var interceptor = new RejectEventSave();
        await using var factory = baseFactory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.RemoveAll<ApplicationDbContext>();
            services.AddDbContext<ApplicationDbContext>(options => options
                .UseInMemoryDatabase(baseFactory.DatabaseName).AddInterceptors(interceptor));
        }));
        using var client = CreateClient(factory);
        var owner = await RegisterAsync(client, "atomicchannelowner");
        var viewer = await RegisterAsync(client, "atomicsubscriber");
        var channelId = await GetChannelIdAsync(client, owner.AccessToken);

        using (var scope = factory.Services.CreateScope())
        {
            var helper = scope.ServiceProvider.GetRequiredService<ChannelSubscriptionHelper>();
            if (!subscribe)
            {
                Assert.True((await helper.SubscribeAsync(channelId, viewer.UserId)).IsSuccess);
            }

            interceptor.FailNextSave = true;
            await Assert.ThrowsAsync<DbUpdateException>(() => subscribe
                ? helper.SubscribeAsync(channelId, viewer.UserId)
                : helper.UnsubscribeAsync(channelId, viewer.UserId));
        }

        using var verification = factory.Services.CreateScope();
        var db = verification.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.Equal(!subscribe, await db.ChannelSubscriptions.AnyAsync());
        Assert.Equal(subscribe ? 0 : 1, await db.ChannelSubscriptionEvents.CountAsync());
        Assert.Equal(subscribe ? 0 : 1, await db.UserNotifications.CountAsync());
    }

    private sealed class RejectEventSave : SaveChangesInterceptor
    {
        public bool FailNextSave { get; set; }

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            var tracker = eventData.Context!.ChangeTracker;
            if (FailNextSave && tracker.Entries<ChannelSubscriptionEvent>().Any(item => item.State == EntityState.Added))
            {
                var state = Assert.Single(tracker.Entries<ChannelSubscription>()).State;
                Assert.Contains(state, new[] { EntityState.Added, EntityState.Deleted });
                throw new DbUpdateException("Injected event save failure.");
            }

            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }
    }
}
