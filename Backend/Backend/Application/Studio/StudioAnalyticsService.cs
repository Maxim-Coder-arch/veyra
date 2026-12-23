using Backend.Application.Common;
using Backend.Application.Contracts.Studio;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Studio;

public sealed class StudioAnalyticsService(ApplicationDbContext db)
{
    public async Task<OperationResult<StudioAnalyticsResponse>> ReadAsync(Guid ownerId, string period, CancellationToken token)
    {
        if (!StudioAnalyticsPeriod.IsValid(period))
            return OperationResult<StudioAnalyticsResponse>.BadRequest("Некорректный период аналитики");

        var owner = await db.Channels.Where(channel => channel.UserId == ownerId && channel.User != null)
            .Select(channel => new { channel.Id, channel.User!.CreatedAt }).SingleOrDefaultAsync(token);
        if (owner == null) return OperationResult<StudioAnalyticsResponse>.NotFound();

        var now = DateTime.UtcNow;
        var range = StudioAnalyticsPeriod.Create(period, now, owner.CreatedAt);
        var from = range.PreviousFrom ?? range.From;
        var videos = db.Videos.AsNoTracking().Where(video => video.AuthorId == ownerId && video.ChannelId == owner.Id)
            .Select(video => video.Id);

        var views = await db.VideoViews.AsNoTracking()
            .Where(item => item.IsQualified && item.QualifiedAt >= from && item.QualifiedAt < now && videos.Contains(item.VideoId))
            .GroupBy(item => item.QualifiedAt!.Value.Date)
            .Select(day => new { Date = day.Key, Count = day.LongCount(), Seconds = day.Sum(item => (long)item.WatchedSeconds) })
            .ToDictionaryAsync(day => day.Date, token);

        var comments = await db.Comments.AsNoTracking()
            .Where(item => !item.IsDeleted && item.CreatedAt >= from && item.CreatedAt < now && videos.Contains(item.VideoId))
            .Where(item => item.AuthorId == ownerId || item.Author == null ||
                item.Author.PrivacySettings == null || item.Author.PrivacySettings.IsProfilePublic)
            .GroupBy(item => item.CreatedAt.Date)
            .Select(day => new { Date = day.Key, Count = day.LongCount() })
            .ToDictionaryAsync(day => day.Date, item => item.Count, token);

        var events = db.ChannelSubscriptionEvents.AsNoTracking().Where(item => item.ChannelId == owner.Id);
        // Existing events have no deployment timestamp. The earliest retained event is a conservative coverage bound.
        var historyFrom = await events.MinAsync(item => (DateTime?)item.CreatedAt, token);
        var subscriptions = await events.Where(item => item.CreatedAt >= from && item.CreatedAt < now)
            .GroupBy(item => item.CreatedAt.Date)
            .Select(day => new { Date = day.Key, Net = day.Sum(item => item.EventType == ChannelSubscriptionEventType.Subscribe ? 1L : -1L) })
            .ToDictionaryAsync(day => day.Date, item => item.Net, token);
        var subscriberCount = await db.ChannelSubscriptions.LongCountAsync(item => item.ChannelId == owner.Id, token);

        // Only the last comparison day is partial. Re-read that bucket with an exact exclusive cutoff.
        if (range.PreviousUntil is { } previousUntil && previousUntil.TimeOfDay != TimeSpan.Zero)
        {
            var day = previousUntil.Date;
            var partial = await db.VideoViews.AsNoTracking()
                .Where(item => item.IsQualified && item.QualifiedAt >= day && item.QualifiedAt < previousUntil && videos.Contains(item.VideoId))
                .GroupBy(item => item.QualifiedAt!.Value.Date)
                .Select(group => new { Date = group.Key, Count = group.LongCount(), Seconds = group.Sum(item => (long)item.WatchedSeconds) })
                .SingleOrDefaultAsync(token);
            if (partial == null) views.Remove(day);
            else views[day] = partial;

            comments[day] = await db.Comments.AsNoTracking()
                .Where(item => !item.IsDeleted && item.CreatedAt >= day && item.CreatedAt < previousUntil && videos.Contains(item.VideoId))
                .Where(item => item.AuthorId == ownerId || item.Author == null ||
                    item.Author.PrivacySettings == null || item.Author.PrivacySettings.IsProfilePublic)
                .LongCountAsync(token);

            subscriptions[day] = await events.Where(item => item.CreatedAt >= day && item.CreatedAt < previousUntil)
                .SumAsync(item => item.EventType == ChannelSubscriptionEventType.Subscribe ? 1L : -1L, token);
        }

        StudioMetricValues Sum(DateTime start, DateTime end, bool recordedLifetime = false)
        {
            long viewCount = 0, watchSeconds = 0, commentCount = 0, net = 0;
            for (var day = start.Date; day < end; day = day.AddDays(1))
            {
                if (views.TryGetValue(day, out var observed))
                {
                    viewCount += observed.Count;
                    watchSeconds += observed.Seconds;
                }
                commentCount += comments.GetValueOrDefault(day);
                net += subscriptions.GetValueOrDefault(day);
            }
            return new StudioMetricValues(viewCount, watchSeconds,
                historyFrom is { } recordedFrom && (recordedLifetime || start >= recordedFrom) ? net : null, commentCount);
        }

        var points = new List<StudioAnalyticsPoint>();
        for (var start = range.From; start < now; start = range.NextBucket(start))
        {
            var next = range.NextBucket(start);
            var end = next < now ? next : now;
            var previousStart = range.Compare(start);
            var previousEnd = range.Compare(end);
            points.Add(new StudioAnalyticsPoint(start, end, previousStart, previousEnd, Sum(start, end),
                previousStart is { } startBefore && previousEnd is { } endBefore ? Sum(startBefore, endBefore) : null));
        }

        return OperationResult<StudioAnalyticsResponse>.Success(new StudioAnalyticsResponse(range.From, now,
            range.PreviousFrom, range.PreviousUntil, historyFrom, subscriberCount, Sum(range.From, now, recordedLifetime: range.Days is null),
            range.PreviousFrom is { } since && range.PreviousUntil is { } until ? Sum(since, until) : null, points));
    }
}
