namespace Backend.Application.Trending;

public sealed class TrendingSettings
{
    public const string SectionName = "Trending";

    public bool Enabled { get; set; } = true;
    public int RecalculationIntervalSeconds { get; set; } = 300;
    public int SnapshotRetentionHours { get; set; } = 24;
    public DateTimeOffset? ViewsAvailableSinceUtc { get; set; }
    public DateTimeOffset? SubscriptionsAvailableSinceUtc { get; set; }

    internal TimeSpan Interval => TimeSpan.FromSeconds(Math.Max(30, RecalculationIntervalSeconds));
    internal TimeSpan Retention => TimeSpan.FromHours(Math.Max(2, SnapshotRetentionHours));
    internal TrendingCoverage Coverage => new(
        ToDatabasePrecision(ViewsAvailableSinceUtc), ToDatabasePrecision(SubscriptionsAvailableSinceUtc));

    private static DateTime? ToDatabasePrecision(DateTimeOffset? value) => value is { } timestamp
        ? new DateTime(timestamp.UtcTicks - timestamp.UtcTicks % 10, DateTimeKind.Utc)
        : null;
}

internal sealed record TrendingCoverage(DateTime? ViewsSinceUtc, DateTime? SubscriptionsSinceUtc)
{
    internal CoverageWindow For(TrendingPeriod period, bool authors)
    {
        if (ViewsSinceUtc is not { } views || (authors && SubscriptionsSinceUtc is null))
        {
            return new(null, null);
        }

        var readyAt = views.AddHours(2 * period.Hours);
        if (!authors)
        {
            return new(views, readyAt);
        }

        var subscriptions = SubscriptionsSinceUtc!.Value;
        var subscriptionsReadyAt = subscriptions.AddHours(period.Hours);
        return new(views > subscriptions ? views : subscriptions,
            readyAt > subscriptionsReadyAt ? readyAt : subscriptionsReadyAt);
    }
}

internal sealed record CoverageWindow(DateTime? AvailableSinceUtc, DateTime? ReadyAtUtc)
{
    internal bool IsReady(DateTime asOfUtc) => ReadyAtUtc is { } readyAt && asOfUtc >= readyAt;
}
