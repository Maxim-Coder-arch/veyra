namespace Backend.Application.Contracts.Studio;

public sealed record StudioSubscriptionCounts(long Subscriptions, long Unsubscriptions)
{
    public long Net => Subscriptions - Unsubscriptions;
}

public sealed record StudioAudiencePoint(DateTime From, DateTime Until, DateTime? PreviousFrom, DateTime? PreviousUntil,
    StudioSubscriptionCounts? Current, StudioSubscriptionCounts? Previous);

public sealed record StudioAudienceResponse(DateTime From, DateTime Until, DateTime? PreviousFrom, DateTime? PreviousUntil,
    DateTime? HistoryFrom, long SubscriberCount, StudioSubscriptionCounts? Current, StudioSubscriptionCounts? Previous,
    IReadOnlyList<StudioAudiencePoint> Points);
