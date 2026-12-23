using Backend.Application.Common;
using Backend.Application.Contracts.Studio;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Studio;

public sealed class StudioPublicationAnalyticsService(ApplicationDbContext db)
{
    private static readonly StudioPublicationMetrics Empty = new(0, 0, 0, 0, 0);

    public async Task<OperationResult<StudioAnalyticsContentResponse>> ReadAsync(
        Guid ownerId, string period, VideoContentType? contentType, string sort, int page, int limit, CancellationToken token)
    {
        if (!StudioAnalyticsPeriod.IsValid(period) || !StudioPublicationAnalyticsQuery.IsSort(sort) ||
            (contentType is { } type && !Enum.IsDefined(type)) || page < 1 || limit is < 1 or > 50)
            return OperationResult<StudioAnalyticsContentResponse>.BadRequest("Некорректные параметры аналитики контента");

        var owner = await StudioAnalyticsOwner.FindAsync(db, ownerId, token);
        if (owner == null) return OperationResult<StudioAnalyticsContentResponse>.NotFound();

        var range = StudioAnalyticsPeriod.Create(period, DateTime.UtcNow, owner.CreatedAt);
        var all = StudioContentFilter.Published(owner.Videos(db), range.Until);
        var current = StudioPublicationAnalyticsQuery.Rows(db, all, ownerId, range.From, range.Until);
        var formats = await StudioPublicationAnalyticsQuery.Formats(current).ToDictionaryAsync(row => row.ContentType, token);
        var earlier = range.PreviousFrom is { } from && range.PreviousUntil is { } until
            ? await StudioPublicationAnalyticsQuery.Formats(StudioPublicationAnalyticsQuery.Rows(db, all, ownerId, from, until))
                .ToDictionaryAsync(row => row.ContentType, token)
            : null;

        var filtered = contentType is { } filter ? current.Where(item => item.ContentType == filter) : current;
        var count = await (contentType is { } category ? all.Where(item => item.ContentType == category) : all).CountAsync(token);
        var pages = (int)Math.Ceiling(count / (double)limit);
        page = Math.Min(page, Math.Max(1, pages));
        var rows = await StudioPublicationAnalyticsQuery.Sort(filtered, sort).Skip((page - 1) * limit).Take(limit).ToListAsync(token);
        var comparisons = Enum.GetValues<VideoContentType>().Select(type => new StudioFormatAnalytics(
            type, formats.GetValueOrDefault(type)?.Metrics() ?? Empty,
            earlier == null ? null : earlier.GetValueOrDefault(type)?.Metrics() ?? Empty)).ToArray();

        return OperationResult<StudioAnalyticsContentResponse>.Success(new StudioAnalyticsContentResponse(
            range.From, range.Until, range.PreviousFrom, range.PreviousUntil, comparisons,
            rows.Select(row => row.ToResponse()).ToArray(), page, pages, count));
    }

    public async Task<OperationResult<StudioPublicationAnalyticsResponse>> ReadPublicationAsync(
        Guid ownerId, Guid videoId, string period, CancellationToken token)
    {
        if (!StudioAnalyticsPeriod.IsValid(period))
            return OperationResult<StudioPublicationAnalyticsResponse>.BadRequest("Некорректный период аналитики");

        var owner = await StudioAnalyticsOwner.FindAsync(db, ownerId, token);
        if (owner == null) return OperationResult<StudioPublicationAnalyticsResponse>.NotFound();

        var range = StudioAnalyticsPeriod.Create(period, DateTime.UtcNow, owner.CreatedAt);
        var publication = StudioContentFilter.Published(owner.Videos(db), range.Until).Where(video => video.Id == videoId);
        var current = await StudioPublicationAnalyticsQuery.Rows(db, publication, ownerId, range.From, range.Until).SingleOrDefaultAsync(token);
        if (current == null) return OperationResult<StudioPublicationAnalyticsResponse>.NotFound();
        var previous = range.PreviousFrom is { } from && range.PreviousUntil is { } until
            ? await StudioPublicationAnalyticsQuery.Rows(db, publication, ownerId, from, until).SingleOrDefaultAsync(token)
            : null;

        var ids = publication.Select(video => video.Id);
        var days = await DailyAsync(ids, range.From, range.Until, token);
        var earlier = range.PreviousFrom is { } start && range.PreviousUntil is { } end
            ? await DailyAsync(ids, start, end, token) : null;

        var points = range.Buckets().Select(bucket => new StudioAnalyticsPoint(bucket.From, bucket.Until,
            bucket.PreviousFrom, bucket.PreviousUntil, Sum(days, bucket.From, bucket.Until),
            earlier is not null && bucket.PreviousFrom is { } beginning && bucket.PreviousUntil is { } ending
                ? Sum(earlier, beginning, ending) : null)).ToArray();

        return OperationResult<StudioPublicationAnalyticsResponse>.Success(new StudioPublicationAnalyticsResponse(
            current.ToResponse(), previous?.ToResponse().Metrics, points));
    }

    private Task<Dictionary<DateTime, WatchDay>> DailyAsync(IQueryable<Guid> ids, DateTime from, DateTime until, CancellationToken token) =>
        StudioAnalyticsQueries.Views(db, ids, from, until).GroupBy(item => item.QualifiedAt!.Value.Date)
            .Select(group => new WatchDay(group.Key, group.LongCount(), group.Sum(item => (long)item.WatchedSeconds)))
            .ToDictionaryAsync(day => day.Date, token);

    private static StudioMetricValues Sum(Dictionary<DateTime, WatchDay> days, DateTime from, DateTime until)
    {
        long count = 0, seconds = 0;
        for (var day = from.Date; day < until; day = day.AddDays(1))
        {
            if (!days.TryGetValue(day, out var item)) continue;
            count += item.Count;
            seconds += item.Seconds;
        }
        return new StudioMetricValues(count, seconds, null, 0);
    }

    private sealed record WatchDay(DateTime Date, long Count, long Seconds);
}
