namespace Backend.Domain.Entities;

public class UserPrivacySettings
{
    public const bool DefaultIsProfilePublic = true;
    public const bool DefaultIsSubscriptionsPublic = true;
    public const bool DefaultIsLikedVideosPublic = false;
    public const bool DefaultIsWatchHistoryPublic = false;
    public const bool DefaultIsDiscoverable = true;

    public Guid UserId { get; set; }

    public bool IsProfilePublic { get; set; } = DefaultIsProfilePublic;
    public bool IsSubscriptionsPublic { get; set; } = DefaultIsSubscriptionsPublic;
    public bool IsLikedVideosPublic { get; set; } = DefaultIsLikedVideosPublic;
    public bool IsWatchHistoryPublic { get; set; } = DefaultIsWatchHistoryPublic;
    public bool IsDiscoverable { get; set; } = DefaultIsDiscoverable;

    public User? User { get; set; }

    public static UserPrivacySettings CreateDefault(Guid userId) => new() { UserId = userId };
}
