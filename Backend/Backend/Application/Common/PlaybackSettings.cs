namespace Backend.Application.Common;

public sealed class PlaybackSettings
{
    public const string SectionName = "Playback";

    public int SessionLifetimeMinutes { get; set; } = 60;
    public int SegmentUrlLifetimeMinutes { get; set; } = 60;
}
