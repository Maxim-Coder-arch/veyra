using Backend.Application.Common;
using Backend.Application.Contracts.Studio;
using Backend.Domain.Entities;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Studio;

public sealed class StudioReachService(ApplicationDbContext db)
{
    public async Task<OperationResult<StudioReachResponse>> ReadAsync(Guid ownerId, string period, CancellationToken token)
    {
        if (!StudioAnalyticsPeriod.IsValid(period))
            return OperationResult<StudioReachResponse>.BadRequest("Некорректный период аналитики");

        var owner = await StudioAnalyticsOwner.FindAsync(db, ownerId, token);
        if (owner == null) return OperationResult<StudioReachResponse>.NotFound();

        var range = StudioAnalyticsPeriod.Create(period, DateTime.UtcNow, owner.CreatedAt);
        var ids = owner.Videos(db).Select(item => item.Id);
        var impressions = db.FeedImpressions.AsNoTracking().Where(item => item.CreatedAt < range.Until && ids.Contains(item.VideoId));
        var first = await impressions.MinAsync(item => (DateTime?)item.CreatedAt, token);
        var current = first is not null ? await ReadCountsAsync(impressions, range.From, range.Until, token) : null;
        var previous = first is { } initial && range.From >= initial &&
                       range.PreviousFrom is { } from && range.PreviousUntil is { } until && from >= initial
            ? await ReadCountsAsync(impressions, from, until, token) : null;

        return OperationResult<StudioReachResponse>.Success(new StudioReachResponse(
            range.From, range.Until, range.PreviousFrom, range.PreviousUntil, first, current, previous));
    }

    internal static IQueryable<StudioReachCounts> Aggregate(IQueryable<FeedImpression> impressions, DateTime from, DateTime until) =>
        impressions.Where(item => item.CreatedAt >= from && item.CreatedAt < until)
            .GroupBy(_ => 1)
            .Select(group => new StudioReachCounts(group.LongCount(),
                group.LongCount(item => item.ClickedAt >= item.CreatedAt && item.ClickedAt < until)));

    private static async Task<StudioReachCounts> ReadCountsAsync(
        IQueryable<FeedImpression> impressions, DateTime from, DateTime until, CancellationToken token) =>
        await Aggregate(impressions, from, until).SingleOrDefaultAsync(token) ?? new StudioReachCounts(0, 0);
}
