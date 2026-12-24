namespace Backend.Application.Contracts.Settings;

public class UpdateNotificationSettingsRequest
{
    public bool? NewVideosFromSubscriptions { get; set; }
    public bool? CommentReplies { get; set; }
    public bool? Mentions { get; set; }
    public bool? NewSubscribers { get; set; }
    public bool? LiveStreamStarted { get; set; }
    public bool? SystemNotifications { get; set; }
    public bool? InAppNotifications { get; set; }
    public bool? EmailNotifications { get; set; }
}
