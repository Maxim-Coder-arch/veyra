using Backend.Domain.Enums;

namespace Backend.Application.Contracts.Notifications;

public sealed record NotificationResponse(
    Guid Id, UserNotificationKind Kind, DateTime CreatedAt, DateTime? ReadAt,
    Guid? ActorId, Guid? VideoId, Guid? CommentId, Guid? ChannelId);

public sealed record NotificationPageResponse(IReadOnlyList<NotificationResponse> Items, string? NextCursor, bool HasMore);

public sealed record ReadNotificationsRequest(IReadOnlyList<Guid>? Ids);
