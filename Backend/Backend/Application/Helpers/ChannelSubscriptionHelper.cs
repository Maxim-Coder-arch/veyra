using Backend.Application.Common;
using Backend.Application.Contracts.Channels;
using Backend.Domain.Entities;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Helpers;

public class ChannelSubscriptionHelper
{
    private readonly ApplicationDbContext _context;

    public ChannelSubscriptionHelper(ApplicationDbContext context)
    {
        _context = context;
    }

    /// <summary>POST /api/channels/{channelId}/subscription: подписка (идемпотентно).</summary>
    public async Task<OperationResult<ChannelSubscriptionResponse>> SubscribeAsync(
        Guid channelId,
        Guid userId,
        CancellationToken cancellationToken = default)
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
            _context.ChannelSubscriptions.Add(new ChannelSubscription
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                ChannelId = channelId,
                CreatedAt = DateTime.UtcNow
            });

            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException)
            {
                // Параллельный запрос уже оформил подписку — уникальный индекс (UserId, ChannelId).
                _context.ChangeTracker.Clear();
            }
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
    public async Task<OperationResult<ChannelSubscriptionResponse>> UnsubscribeAsync(
        Guid channelId,
        Guid userId,
        CancellationToken cancellationToken = default)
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
