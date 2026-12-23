namespace Backend.Application.Contracts.Studio;

public sealed record StudioMetricValues(long Views, long WatchSeconds, long? Subscribers, long Comments);
public sealed record StudioAnalyticsPoint(DateTime From, DateTime Until, DateTime? PreviousFrom,
    DateTime? PreviousUntil, StudioMetricValues Current, StudioMetricValues? Previous);
public sealed record StudioAnalyticsResponse(DateTime From, DateTime Until,
    DateTime? PreviousFrom, DateTime? PreviousUntil, DateTime? SubscriptionHistoryFrom,
    long SubscriberCount, StudioMetricValues Current, StudioMetricValues? Previous,
    IReadOnlyList<StudioAnalyticsPoint> Points);
