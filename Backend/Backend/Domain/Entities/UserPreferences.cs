namespace Backend.Domain.Entities;

public class UserPreferences
{
    public const string DefaultThemeName = "graphite";
    public const string DefaultLanguageCode = "ru";
    public const string DefaultQualityValue = "auto";

    public const bool DefaultReduceMotionValue = false;
    public const bool DefaultAutoplayNextValue = true;
    public const bool DefaultAutoplayPreviewsValue = true;
    public const bool DefaultSubtitlesValue = false;
    public const bool DefaultPreviewSoundValue = false;

    public Guid UserId { get; set; }

    public string Theme { get; set; } = DefaultThemeName;
    public string Language { get; set; } = DefaultLanguageCode;
    public bool ReduceMotion { get; set; } = DefaultReduceMotionValue;

    public bool AutoplayNextVideo { get; set; } = DefaultAutoplayNextValue;
    public bool AutoplayPreviews { get; set; } = DefaultAutoplayPreviewsValue;
    public string DefaultVideoQuality { get; set; } = DefaultQualityValue;
    public bool DefaultSubtitlesEnabled { get; set; } = DefaultSubtitlesValue;
    public bool PreviewSoundEnabled { get; set; } = DefaultPreviewSoundValue;

    public User? User { get; set; }

    public static UserPreferences CreateDefault(Guid userId) => new() { UserId = userId };
}
