namespace Backend.Application.Contracts.Studio;

public sealed record StudioReachCounts(long Impressions, long Clicks)
{
    public double? ClickThroughRate => Impressions == 0 ? null : (double)Clicks / Impressions;
}

public sealed record StudioReachResponse(DateTime From, DateTime Until, DateTime? PreviousFrom, DateTime? PreviousUntil,
    DateTime? HistoryFrom, StudioReachCounts? Current, StudioReachCounts? Previous);
