using Backend.Domain.Enums;

namespace Backend.Application.Contracts.Studio;

public sealed record StudioPublication(
    Guid Id, string Title, string? ThumbnailUrl, VideoContentType ContentType,
    DateTime PublishedAt, VideoVisibility Visibility, long ViewsCount, int CommentsCount, int LikesCount);

public sealed record StudioContentItem(Guid Id, string Title, string Status);
public sealed record StudioContentBucket(string Filter, int Count, IReadOnlyList<StudioContentItem> Items);
public sealed record StudioContentResponse(
    IReadOnlyList<StudioPublication> Publications,
    IReadOnlyList<StudioContentBucket> Buckets);
