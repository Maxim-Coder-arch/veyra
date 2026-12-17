namespace Backend.Domain.Entities;

public class UserNotificationSettings
{
    public const bool DefaultNewVideosFromSubscriptions = true;
    public const bool DefaultCommentReplies = true;
    public const bool DefaultMentions = true;
    public const bool DefaultNewSubscribers = true;
    public const bool DefaultLiveStreamStarted = true;
    public const bool DefaultSystemNotifications = true;
    public const bool DefaultInAppNotifications = true;
    public const bool DefaultEmailNotifications = false;

    public Guid UserId { get; set; }

    public bool NewVideosFromSubscriptions { get; set; } = DefaultNewVideosFromSubscriptions;
    public bool CommentReplies { get; set; } = DefaultCommentReplies;
    public bool Mentions { get; set; } = DefaultMentions;
    public bool NewSubscribers { get; set; } = DefaultNewSubscribers;
    public bool LiveStreamStarted { get; set; } = DefaultLiveStreamStarted;
    public bool SystemNotifications { get; set; } = DefaultSystemNotifications;
    public bool InAppNotifications { get; set; } = DefaultInAppNotifications;
    public bool EmailNotifications { get; set; } = DefaultEmailNotifications;

    public User? User { get; set; }

    public static UserNotificationSettings CreateDefault(Guid userId) => new() { UserId = userId };
}
