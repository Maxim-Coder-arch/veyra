namespace Backend.Application.Contracts.Settings;

public class UserPreferencesResponse
{
    public string Theme { get; set; } = Domain.Entities.UserPreferences.DefaultThemeName;
    public string Language { get; set; } = string.Empty;
    public bool ReduceMotion { get; set; }

    public bool AutoplayNextVideo { get; set; }
    public bool AutoplayPreviews { get; set; }
    public string DefaultVideoQuality { get; set; } = string.Empty;
    public bool DefaultSubtitlesEnabled { get; set; }
    public bool PreviewSoundEnabled { get; set; }
}
