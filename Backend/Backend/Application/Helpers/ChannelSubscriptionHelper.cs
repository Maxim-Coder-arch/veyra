using Backend.Application.Common;
using Backend.Application.Contracts.Channels;
using Backend.Application.Notifications;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Helpers;

public class ChannelSubscriptionHelper
{
    private readonly ApplicationDbContext _context;

    private readonly NotificationPublisher _notifications;

    public ChannelSubscriptionHelper(ApplicationDbContext context, NotificationPublisher notifications)
    {
        _context = context;
        _notifications = notifications;
    }

    /// <summary>POST /api/channels/{channelId}/subscription: подписка (идемпотентно).</summary>
    public Task<OperationResult<ChannelSubscriptionResponse>> SubscribeAsync(
        Guid channelId,
        Guid userId,
        CancellationToken cancellationToken = default) =>
        UserWriteTransaction.RunAsync(
            _context, userId, () => SubscribeCoreAsync(channelId, userId, cancellationToken), cancellationToken);

    private async Task<OperationResult<ChannelSubscriptionResponse>> SubscribeCoreAsync(
        Guid channelId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var channel = await GetChannelAsync(channelId, cancellationToken);
        if (channel == null)
        {
            return OperationResult<ChannelSubscriptionResponse>.NotFound("Канал не найден");
        }

        if (channel.UserId == userId)
        {
            return OperationResult<ChannelSubscriptionResponse>.BadRequest("Нельзя подписаться на свой канал");
        }

        if (!channel.IsProfilePublic)
        {
            // Скрытый профиль не отличаем от несуществующего канала.
            return OperationResult<ChannelSubscriptionResponse>.NotFound("Канал не найден");
        }

        var existing = await _context.ChannelSubscriptions
            .FirstOrDefaultAsync(s => s.UserId == userId && s.ChannelId == channelId, cancellationToken);

        if (existing == null)
        {
            var now = DateTime.UtcNow;
            var subscription = new ChannelSubscription
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                ChannelId = channelId,
                CreatedAt = now
            };
            _context.ChannelSubscriptions.Add(subscription);

            _context.ChannelSubscriptionEvents.Add(new ChannelSubscriptionEvent
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                ChannelId = channelId,
                EventType = ChannelSubscriptionEventType.Subscribe,
                CreatedAt = now
            });
            await _notifications.SubscriberAddedAsync(subscription, channel.UserId, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }

        var subscribersCount = await _context.ChannelSubscriptions
            .AsNoTracking()
            .CountAsync(s => s.ChannelId == channelId, cancellationToken);

        return OperationResult<ChannelSubscriptionResponse>.Success(new ChannelSubscriptionResponse
        {
            ChannelId = channelId,
            IsSubscribed = true,
            SubscribersCount = subscribersCount
        });
    }

    /// <summary>DELETE /api/channels/{channelId}/subscription: отписка (идемпотентно).</summary>
    public Task<OperationResult<ChannelSubscriptionResponse>> UnsubscribeAsync(
        Guid channelId,
        Guid userId,
        CancellationToken cancellationToken = default) =>
        UserWriteTransaction.RunAsync(
            _context, userId, () => UnsubscribeCoreAsync(channelId, userId, cancellationToken), cancellationToken);

    private async Task<OperationResult<ChannelSubscriptionResponse>> UnsubscribeCoreAsync(
        Guid channelId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var channel = await GetChannelAsync(channelId, cancellationToken);
        if (channel == null)
        {
            return OperationResult<ChannelSubscriptionResponse>.NotFound("Канал не найден");
        }

        if (channel.UserId == userId)
        {
            return OperationResult<ChannelSubscriptionResponse>.BadRequest("Нельзя отписаться от своего канала");
        }

        if (!channel.IsProfilePublic)
        {
            return OperationResult<ChannelSubscriptionResponse>.NotFound("Канал не найден");
        }

        var existing = await _context.ChannelSubscriptions
            .FirstOrDefaultAsync(s => s.UserId == userId && s.ChannelId == channelId, cancellationToken);

        if (existing != null)
        {
            _context.ChannelSubscriptions.Remove(existing);
            _context.ChannelSubscriptionEvents.Add(new ChannelSubscriptionEvent
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                ChannelId = channelId,
                EventType = ChannelSubscriptionEventType.Unsubscribe,
                CreatedAt = DateTime.UtcNow
            });
            await _context.SaveChangesAsync(cancellationToken);
        }

        var subscribersCount = await _context.ChannelSubscriptions
            .AsNoTracking()
            .CountAsync(s => s.ChannelId == channelId, cancellationToken);

        return OperationResult<ChannelSubscriptionResponse>.Success(new ChannelSubscriptionResponse
        {
            ChannelId = channelId,
            IsSubscribed = false,
            SubscribersCount = subscribersCount
        });
    }

    private async Task<ChannelAccess?> GetChannelAsync(Guid channelId, CancellationToken cancellationToken)
    {
        if (channelId == Guid.Empty)
        {
            return null;
        }

        return await _context.Channels
            .AsNoTracking()
            .Where(c => c.Id == channelId)
            .Select(c => new ChannelAccess(
                c.UserId,
                c.User == null ||
                c.User.PrivacySettings == null ||
                c.User.PrivacySettings.IsProfilePublic))
            .FirstOrDefaultAsync(cancellationToken);
    }

    private sealed record ChannelAccess(Guid UserId, bool IsProfilePublic);
}
