using Backend.Domain.Enums;

namespace Backend.Application.Contracts.Studio;

public sealed record StudioPublicationMetrics(long Views, long WatchSeconds, long Likes, long Dislikes, long Comments)
{
    public double? AverageWatchSeconds => Views == 0 ? null : (double)WatchSeconds / Views;
}

public sealed record StudioPublicationAnalytics(Guid Id, string Title, string? ThumbnailUrl, DateTime PublishedAt,
    VideoContentType ContentType, StudioPublicationMetrics Metrics);
public sealed record StudioFormatAnalytics(VideoContentType ContentType, StudioPublicationMetrics Current, StudioPublicationMetrics? Previous);
public sealed record StudioAnalyticsContentResponse(DateTime From, DateTime Until, DateTime? PreviousFrom, DateTime? PreviousUntil,
    IReadOnlyList<StudioFormatAnalytics> Formats, IReadOnlyList<StudioPublicationAnalytics> Items, int Page, int TotalPages, int TotalCount);
public sealed record StudioWatchCounts(long Views, long WatchSeconds);
public sealed record StudioPublicationPoint(DateTime From, DateTime Until, DateTime? PreviousFrom, DateTime? PreviousUntil,
    StudioWatchCounts Current, StudioWatchCounts? Previous);
public sealed record StudioPublicationAnalyticsResponse(StudioPublicationAnalytics Publication, StudioPublicationMetrics? Previous,
    IReadOnlyList<StudioPublicationPoint> Points);
