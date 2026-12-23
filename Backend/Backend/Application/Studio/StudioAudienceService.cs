using Backend.Application.Common;
using Backend.Application.Contracts.Studio;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Studio;

public sealed class StudioAudienceService(ApplicationDbContext db)
{
    public async Task<OperationResult<StudioAudienceResponse>> ReadAsync(Guid ownerId, string period, CancellationToken token)
    {
        if (!StudioAnalyticsPeriod.IsValid(period))
            return OperationResult<StudioAudienceResponse>.BadRequest("Некорректный период аналитики");

        var owner = await StudioAnalyticsOwner.FindAsync(db, ownerId, token);
        if (owner == null) return OperationResult<StudioAudienceResponse>.NotFound();

        var range = StudioAnalyticsPeriod.Create(period, DateTime.UtcNow, owner.CreatedAt);
        var history = await StudioSubscriptionHistory.ReadAsync(db, owner.ChannelId, range, token);
        var total = await db.ChannelSubscriptions.LongCountAsync(item => item.ChannelId == owner.ChannelId, token);
        var lifetime = range.Days is null;

        var points = range.Buckets().Select(bucket => new StudioAudiencePoint(
            lifetime && history.From is { } first && first > bucket.From && first < bucket.Until ? first : bucket.From,
            bucket.Until, bucket.PreviousFrom, bucket.PreviousUntil,
            history.Read(bucket.From, bucket.Until, recordedLifetime: lifetime),
            bucket.PreviousFrom is { } start && bucket.PreviousUntil is { } end ? history.Read(start, end, previous: true) : null))
            .ToArray();

        return OperationResult<StudioAudienceResponse>.Success(new StudioAudienceResponse(
            range.From, range.Until, range.PreviousFrom, range.PreviousUntil, history.From, total,
            history.Read(range.From, range.Until, recordedLifetime: lifetime),
            range.PreviousFrom is { } from && range.PreviousUntil is { } until ? history.Read(from, until, previous: true) : null,
            points));
    }
}
