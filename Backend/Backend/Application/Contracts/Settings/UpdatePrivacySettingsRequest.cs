namespace Backend.Application.Contracts.Settings;

public class UpdatePrivacySettingsRequest
{
    public bool? IsProfilePublic { get; set; }
    public bool? IsSubscriptionsPublic { get; set; }
    public bool? IsLikedVideosPublic { get; set; }
    public bool? IsWatchHistoryPublic { get; set; }
    public bool? IsDiscoverable { get; set; }
}
