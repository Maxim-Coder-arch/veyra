using Backend.Application.Contracts.Videos;

namespace Backend.Application.Contracts.Trending;

public sealed record TrendingOverviewResponse(
    string Period, Guid? SnapshotId, DateTime AsOfUtc,
    TrendingPageResponse Videos, TrendingPageResponse Shorts,
    TrendingPageResponse Authors, TrendingPageResponse Categories);

public sealed record TrendingPageResponse(
    string Period, string Type, string Status, Guid? SnapshotId, DateTime AsOfUtc,
    DateTime? AvailableSinceUtc, DateTime? ReadyAtUtc,
    IReadOnlyList<TrendingItemResponse> Items, string? NextCursor, bool HasMore);

public sealed record TrendingItemResponse(
    Guid EntityId, int Position, double Score, long CurrentViews, long PreviousViews,
    long? Commenters, double? RepeatSignal, long? NetSubscribers, long? StartingSubscribers,
    int? ActivePublications, VideoCardResponse? Video, TrendingChannelResponse? Channel,
    TrendingCategoryResponse? Category);

public sealed record TrendingChannelResponse(
    Guid Id, string Name, string Slug, string? AvatarUrl, string? BannerUrl,
    long SubscribersCount, VideoCardResponse? LatestVideo);

public sealed record TrendingCategoryResponse(Guid Id, string Name, IReadOnlyList<VideoCardResponse> Videos);
