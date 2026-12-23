namespace Backend.Application.Studio;

internal sealed record StudioAnalyticsPeriod(DateTime From, DateTime Until, int? Days)
{
    internal DateTime? PreviousFrom => Days is { } days ? From.AddDays(-days) : null;
    internal DateTime? PreviousUntil => Days is { } days ? Until.AddDays(-days) : null;

    internal static bool IsValid(string period) => period is "7" or "28" or "90" or "365" or "all";

    internal static StudioAnalyticsPeriod Create(string period, DateTime now, DateTime accountCreated)
    {
        if (period == "all")
        {
            return new StudioAnalyticsPeriod(new DateTime(accountCreated.Year, accountCreated.Month, 1, 0, 0, 0, DateTimeKind.Utc), now, null);
        }

        var days = int.Parse(period, System.Globalization.CultureInfo.InvariantCulture);
        return new StudioAnalyticsPeriod(now.Date.AddDays(1 - days), now, days);
    }

    internal DateTime NextBucket(DateTime start) => Days switch
    {
        null => start.AddMonths(1),
        >= 365 => start.AddDays(7),
        _ => start.AddDays(1)
    };

    internal DateTime? Compare(DateTime day) => Days is { } days ? day.AddDays(-days) : null;

    internal bool SubscriptionHistoryCovers(DateTime start, DateTime? historyFrom) =>
        historyFrom is { } recordedFrom && (Days is null || start >= recordedFrom);
}
