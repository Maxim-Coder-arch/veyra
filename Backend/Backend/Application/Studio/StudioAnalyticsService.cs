using Backend.Application.Common;
using Backend.Application.Contracts.Studio;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Studio;

public sealed class StudioAnalyticsService(ApplicationDbContext db)
{
    public async Task<OperationResult<StudioAnalyticsResponse>> ReadAsync(Guid ownerId, string period, CancellationToken token)
    {
        if (!StudioAnalyticsPeriod.IsValid(period))
            return OperationResult<StudioAnalyticsResponse>.BadRequest("Некорректный период аналитики");

        var owner = await StudioAnalyticsOwner.FindAsync(db, ownerId, token);
        if (owner == null) return OperationResult<StudioAnalyticsResponse>.NotFound();

        var range = StudioAnalyticsPeriod.Create(period, DateTime.UtcNow, owner.CreatedAt);
        var ids = owner.Videos(db).Select(video => video.Id);
        var history = await StudioSubscriptionHistory.ReadAsync(db, owner.ChannelId, range, token);
        var current = await ReadDaysAsync(ids, ownerId, range.From, range.Until, token);
        var previous = range.PreviousFrom is { } start && range.PreviousUntil is { } end
            ? await ReadDaysAsync(ids, ownerId, start, end, token)
            : null;
        var subscriberCount = await db.ChannelSubscriptions.LongCountAsync(item => item.ChannelId == owner.ChannelId, token);

        StudioMetricValues Values(DateTime from, DateTime until, bool prior = false)
        {
            var data = prior ? previous! : current;
            var (views, seconds, comments) = data.Sum(from, until);
            return new StudioMetricValues(views, seconds,
                history.Read(from, until, prior, recordedLifetime: range.Days is null)?.Net, comments);
        }

        var points = range.Buckets().Select(bucket => new StudioAnalyticsPoint(bucket.From, bucket.Until,
            bucket.PreviousFrom, bucket.PreviousUntil, Values(bucket.From, bucket.Until),
            bucket.PreviousFrom is { } from && bucket.PreviousUntil is { } until ? Values(from, until, prior: true) : null))
            .ToArray();

        return OperationResult<StudioAnalyticsResponse>.Success(new StudioAnalyticsResponse(range.From, range.Until,
            range.PreviousFrom, range.PreviousUntil, history.From, subscriberCount, Values(range.From, range.Until),
            range.PreviousFrom is { } since && range.PreviousUntil is { } to ? Values(since, to, prior: true) : null, points));
    }

    private async Task<AnalyticsDays> ReadDaysAsync(IQueryable<Guid> ids, Guid ownerId, DateTime from, DateTime to, CancellationToken token)
    {
        var views = await StudioAnalyticsQueries.Views(db, ids, from, to)
            .GroupBy(item => item.QualifiedAt!.Value.Date)
            .Select(day => new ViewDay(day.Key, day.LongCount(), day.Sum(item => (long)item.WatchedSeconds)))
            .ToDictionaryAsync(day => day.Date, token);
        var comments = await StudioAnalyticsQueries.Comments(db, ids, ownerId, from, to)
            .GroupBy(item => item.CreatedAt.Date)
            .Select(day => new { Date = day.Key, Count = day.LongCount() })
            .ToDictionaryAsync(day => day.Date, item => item.Count, token);
        return new AnalyticsDays(views, comments);
    }

    private sealed record ViewDay(DateTime Date, long Count, long Seconds);

    private sealed record AnalyticsDays(Dictionary<DateTime, ViewDay> Views, Dictionary<DateTime, long> Comments)
    {
        internal (long Views, long WatchSeconds, long Comments) Sum(DateTime from, DateTime until)
        {
            long viewCount = 0, watchSeconds = 0, commentCount = 0;
            for (var day = from.Date; day < until; day = day.AddDays(1))
            {
                if (Views.TryGetValue(day, out var observed))
                {
                    viewCount += observed.Count;
                    watchSeconds += observed.Seconds;
                }
                commentCount += Comments.GetValueOrDefault(day);
            }
            return (viewCount, watchSeconds, commentCount);
        }
    }
}
