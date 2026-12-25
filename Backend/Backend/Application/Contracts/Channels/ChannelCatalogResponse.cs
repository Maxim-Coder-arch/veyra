using Backend.Domain.Enums;

namespace Backend.Application.Contracts.Channels;

public sealed record ChannelCatalogResponse(
    Guid Id,
    string Name,
    string Slug,
    string? Description,
    string? AvatarUrl,
    string? BannerUrl,
    int SubscribersCount,
    List<ChannelPublicationPreview> Publications);

public sealed record ChannelPublicationPreview(
    Guid VideoId,
    VideoContentType ContentType,
    string Title,
    string? ThumbnailUrl,
    DateTime PublishedAt,
    long ViewsCount,
    int? DurationSeconds);
