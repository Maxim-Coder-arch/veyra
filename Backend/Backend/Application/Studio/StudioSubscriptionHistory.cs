using Backend.Application.Contracts.Studio;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Studio;

internal sealed class StudioSubscriptionHistory
{
    private readonly Dictionary<DateTime, SubscriptionDay> _current;
    private readonly Dictionary<DateTime, SubscriptionDay> _previous;

    private StudioSubscriptionHistory(DateTime? from, Dictionary<DateTime, SubscriptionDay> current,
        Dictionary<DateTime, SubscriptionDay> previous)
    {
        From = from;
        _current = current;
        _previous = previous;
    }

    internal DateTime? From { get; }

    internal static async Task<StudioSubscriptionHistory> ReadAsync(
        ApplicationDbContext db, Guid channelId, StudioAnalyticsPeriod range, CancellationToken token)
    {
        var events = db.ChannelSubscriptionEvents.AsNoTracking()
            .Where(item => item.ChannelId == channelId && item.CreatedAt < range.Until);
        // Existing events do not record a deployment timestamp, so do not claim coverage before the first retained event.
        var from = await events.MinAsync(item => (DateTime?)item.CreatedAt, token);
        var current = await Daily(events, range.From, range.Until).ToDictionaryAsync(day => day.Date, token);
        var previous = range.PreviousFrom is { } start && range.PreviousUntil is { } end
            ? await Daily(events, start, end).ToDictionaryAsync(day => day.Date, token)
            : new Dictionary<DateTime, SubscriptionDay>();
        return new StudioSubscriptionHistory(from, current, previous);
    }

    internal static IQueryable<SubscriptionDay> Daily(IQueryable<ChannelSubscriptionEvent> events, DateTime from, DateTime until) =>
        events.Where(item => item.CreatedAt >= from && item.CreatedAt < until)
            .GroupBy(item => item.CreatedAt.Date)
            .Select(day => new SubscriptionDay(day.Key,
                day.LongCount(item => item.EventType == ChannelSubscriptionEventType.Subscribe),
                day.LongCount(item => item.EventType == ChannelSubscriptionEventType.Unsubscribe)));

    internal StudioSubscriptionCounts? Read(DateTime from, DateTime until, bool previous = false, bool recordedLifetime = false)
    {
        if (From is not { } supported || until <= supported || (!recordedLifetime && from < supported))
            return null;

        var days = previous ? _previous : _current;
        long subscriptions = 0, unsubscriptions = 0;
        for (var day = from.Date; day < until; day = day.AddDays(1))
        {
            if (!days.TryGetValue(day, out var item)) continue;
            subscriptions += item.Subscriptions;
            unsubscriptions += item.Unsubscriptions;
        }
        return new StudioSubscriptionCounts(subscriptions, unsubscriptions);
    }

    internal sealed record SubscriptionDay(DateTime Date, long Subscriptions, long Unsubscriptions);
}
