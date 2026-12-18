namespace Backend.Application.Common;

public sealed class VideoStatsSettings
{
    public const string SectionName = "VideoStats";

    public bool Enabled { get; set; } = true;
    public int RecalculationIntervalSeconds { get; set; } = 300;
    public int RecalculationWindowHours { get; set; } = 720;
}
