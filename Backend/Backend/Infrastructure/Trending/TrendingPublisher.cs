using System.Data;
using Backend.Application.Trending;
using Backend.Domain.Entities;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Backend.Infrastructure.Trending;

internal sealed class TrendingPublisher(
    ApplicationDbContext db, TrendingMetrics metrics, IOptions<TrendingSettings> settings)
{
    internal const long AdvisoryLockKey = 858470163224108972;

    internal Task<bool> PublishAsync(CancellationToken cancellationToken) =>
        db.Database.CreateExecutionStrategy().ExecuteAsync(async token =>
        {
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, token);
            var hasLock = await db.Database.SqlQuery<bool>(
                $"""SELECT pg_try_advisory_xact_lock({AdvisoryLockKey}) AS "Value" """).SingleAsync(token);
            if (!hasLock)
            {
                return false;
            }

            var asOfUtc = await db.Database.SqlQuery<DateTime>(
                $"""SELECT transaction_timestamp() AS "Value" """).SingleAsync(token);
            var coverage = settings.Value.Coverage;
            var latest = await db.TrendingSnapshots.AsNoTracking().OrderByDescending(row => row.AsOfUtc)
                .FirstOrDefaultAsync(token);
            if (latest is not null && (latest.AsOfUtc >= asOfUtc ||
                (latest.AsOfUtc > asOfUtc - settings.Value.Interval &&
                 latest.ViewsAvailableSinceUtc == coverage.ViewsSinceUtc &&
                 latest.SubscriptionsAvailableSinceUtc == coverage.SubscriptionsSinceUtc)))
            {
                return false;
            }

            var snapshot = new TrendingSnapshot
            {
                Id = Guid.NewGuid(),
                AsOfUtc = asOfUtc,
                ViewsAvailableSinceUtc = coverage.ViewsSinceUtc,
                SubscriptionsAvailableSinceUtc = coverage.SubscriptionsSinceUtc
            };
            var viewPeriods = TrendingPeriod.All.Where(period => coverage.For(period, authors: false).IsReady(asOfUtc))
                .Select(period => period.Hours).ToArray();
            var authorPeriods = TrendingPeriod.All.Where(period => coverage.For(period, authors: true).IsReady(asOfUtc))
                .Select(period => period.Hours).ToArray();

            var publications = (viewPeriods.Length == 0
                ? new List<PublicationMetrics>()
                : await metrics.PublicationsAsync(asOfUtc, viewPeriods, token)).ToLookup(row => row.PeriodHours);
            var subscriptions = (authorPeriods.Length == 0
                ? new List<SubscriberMetrics>()
                : await metrics.SubscribersAsync(asOfUtc, authorPeriods,
                    authorPeriods.SelectMany(hours => publications[hours])
                        .Where(row => row.ChannelDiscoverable && row.CurrentViews > 0)
                        .Select(row => row.ChannelId).Distinct().ToArray(),
                    token)).ToLookup(row => row.PeriodHours);

            db.TrendingSnapshots.Add(snapshot);
            foreach (var period in TrendingPeriod.All.Where(period => viewPeriods.Contains(period.Hours)))
            {
                var rows = publications[period.Hours].ToArray();
                var entries = TrendingSnapshotRanking.Publications(rows, period)
                    .Concat(TrendingSnapshotRanking.Categories(rows, period));
                if (authorPeriods.Contains(period.Hours))
                {
                    entries = entries.Concat(TrendingSnapshotRanking.Authors(rows, subscriptions[period.Hours], period));
                }

                db.TrendingEntries.AddRange(TrendingSnapshotRanking.Position(snapshot.Id, period, entries));
            }

            await db.SaveChangesAsync(token);
            var expireBefore = asOfUtc - settings.Value.Retention;
            await db.TrendingSnapshots.Where(row => row.AsOfUtc < expireBefore).ExecuteDeleteAsync(token);
            await transaction.CommitAsync(token);
            return true;
        }, cancellationToken);
}
