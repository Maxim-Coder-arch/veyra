namespace Backend.Application.Contracts.Settings;

public class UpdateUserPreferencesRequest
{
    public string? Theme { get; set; }
    public string? Language { get; set; }
    public bool? ReduceMotion { get; set; }

    public bool? AutoplayNextVideo { get; set; }
    public bool? AutoplayPreviews { get; set; }
    public string? DefaultVideoQuality { get; set; }
    public bool? DefaultSubtitlesEnabled { get; set; }
    public bool? PreviewSoundEnabled { get; set; }
}
