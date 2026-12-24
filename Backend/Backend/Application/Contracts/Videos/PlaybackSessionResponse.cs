namespace Backend.Application.Contracts.Videos;

public class PlaybackSessionResponse
{
    public Guid SessionId { get; set; }
    public Guid VideoId { get; set; }
    public string MasterPlaylistUrl { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public PlaybackPreferencesResponse Preferences { get; set; } = null!;
}

public sealed record PlaybackPreferencesResponse(
    string Language, string DefaultVideoQuality, int? InitialVariantHeight,
    bool DefaultSubtitlesEnabled, bool AutoplayNextVideo);
