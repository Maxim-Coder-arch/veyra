using Backend.Application.Trending;
using Backend.Domain.Entities;
using Backend.Domain.Enums;

namespace Backend.Infrastructure.Trending;

internal static class TrendingSnapshotRanking
{
    internal static IEnumerable<TrendingEntry> Publications(
        IReadOnlyList<PublicationMetrics> rows, TrendingPeriod period)
    {
        foreach (var row in rows.Where(row => TrendingRanking.MeetsViewThreshold(
                     row.CurrentViews, row.PreviousViews, period)))
        {
            var isShort = row.ContentType == (int)VideoContentType.Short;
            var repeat = isShort
                ? TrendingRanking.RepeatSignal(row.RawCurrentViews, row.IdentifiedSessions, row.KnownViewers, row.RepeatViewers)
                : null;
            yield return new()
            {
                EntityId = row.VideoId,
                Type = isShort ? TrendingType.Shorts : TrendingType.Videos,
                CurrentViews = row.CurrentViews,
                PreviousViews = row.PreviousViews,
                Commenters = row.Commenters,
                RepeatSignal = repeat,
                Score = isShort
                    ? TrendingRanking.Short(row.CurrentViews, row.PreviousViews, row.Commenters, repeat, period)
                    : TrendingRanking.Video(row.CurrentViews, row.PreviousViews, row.Commenters, period)
            };
        }
    }

    internal static IEnumerable<TrendingEntry> Authors(
        IReadOnlyList<PublicationMetrics> rows, IEnumerable<SubscriberMetrics> subscribers, TrendingPeriod period)
    {
        var views = rows.Where(row => row.ChannelDiscoverable).GroupBy(row => row.ChannelId).ToDictionary(
            group => group.Key, group => (
                Current: group.Sum(row => row.CurrentViews),
                Previous: group.Sum(row => row.PreviousViews)));
        foreach (var subscriber in subscribers)
        {
            var (current, previous) = views.GetValueOrDefault(subscriber.ChannelId);
            var starting = TrendingRanking.StartingSubscribers(subscriber.ActiveSubscribers, subscriber.NetSubscribers);
            if (starting is null || (subscriber.NetSubscribers < period.MinimumSubscribers &&
                !TrendingRanking.MeetsViewThreshold(current, previous, period)))
            {
                continue;
            }

            yield return new()
            {
                EntityId = subscriber.ChannelId,
                Type = TrendingType.Authors,
                CurrentViews = current,
                PreviousViews = previous,
                NetSubscribers = subscriber.NetSubscribers,
                StartingSubscribers = starting.Value,
                Score = TrendingRanking.Author(current, previous, subscriber.NetSubscribers, starting.Value, period)
            };
        }
    }

    internal static IEnumerable<TrendingEntry> Categories(IReadOnlyList<PublicationMetrics> rows, TrendingPeriod period)
    {
        foreach (var group in rows.GroupBy(row => row.CategoryId))
        {
            var current = group.Sum(row => Math.Min(row.CurrentViews, period.CategoryViewCap));
            var previous = group.Sum(row => Math.Min(row.PreviousViews, period.CategoryViewCap));
            var breadth = group.Count(row => row.CurrentViews >= period.BreadthThreshold);
            if (breadth < 2 || !TrendingRanking.MeetsViewThreshold(current, previous, period))
            {
                continue;
            }

            yield return new()
            {
                EntityId = group.Key,
                Type = TrendingType.Categories,
                CurrentViews = current,
                PreviousViews = previous,
                ActivePublications = breadth,
                Score = TrendingRanking.Category(current, previous, breadth, period)
            };
        }
    }

    internal static IEnumerable<TrendingEntry> Position(
        Guid snapshotId, TrendingPeriod period, IEnumerable<TrendingEntry> entries)
    {
        foreach (var lane in entries.Where(item => item.Score > 0).GroupBy(item => item.Type))
        {
            var position = 0;
            foreach (var entry in lane.OrderByDescending(row => row.Score)
                         .ThenByDescending(row => row.CurrentViews).ThenBy(row => row.EntityId))
            {
                entry.SnapshotId = snapshotId;
                entry.PeriodHours = period.Hours;
                entry.Position = ++position;
                yield return entry;
            }
        }
    }
}
