using Backend.Domain.Entities;
using Backend.Domain.Enums;

namespace Backend.Application.Notifications;

internal static class NotificationPolicy
{
    internal static bool Allows(UserNotificationSettings settings, UserNotificationKind kind) => kind switch
    {
        UserNotificationKind.NewVideo => settings.NewVideosFromSubscriptions,
        UserNotificationKind.CommentReply => settings.CommentReplies,
        UserNotificationKind.Mention => settings.Mentions,
        UserNotificationKind.NewSubscriber => settings.NewSubscribers,
        UserNotificationKind.PasswordChanged or UserNotificationKind.EmailChanged => settings.SystemNotifications,
        _ => false
    };

    internal static IQueryable<UserNotification> Visible(IQueryable<UserNotification> query) =>
        query.Where(item =>
            (item.ActorId == null || (item.Actor != null && item.Actor.Status == UserStatus.Active &&
                (item.Actor.PrivacySettings == null || item.Actor.PrivacySettings.IsProfilePublic))) &&
            (item.CommentId == null || (item.Comment != null && !item.Comment.IsDeleted)) &&
            (item.ChannelId == null || (item.Channel != null && item.Channel.User != null &&
                item.Channel.User.Status == UserStatus.Active &&
                (item.Channel.User.PrivacySettings == null || item.Channel.User.PrivacySettings.IsProfilePublic))) &&
            (item.VideoId == null || (item.Video != null &&
                (item.Video.AuthorId == item.RecipientId ||
                 (item.Video.Status == VideoStatus.Ready &&
                  (item.Video.Visibility == VideoVisibility.Public ||
                   (item.Kind != UserNotificationKind.NewVideo && item.Video.Visibility == VideoVisibility.Unlisted)) &&
                  item.Video.Author != null && item.Video.Author.Status == UserStatus.Active &&
                  (item.Video.Author.PrivacySettings == null || item.Video.Author.PrivacySettings.IsProfilePublic))))));
}
