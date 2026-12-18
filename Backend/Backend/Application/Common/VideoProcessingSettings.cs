namespace Backend.Application.Common;

public sealed class VideoProcessingSettings
{
    public const string SectionName = "VideoProcessing";

    public bool Enabled { get; set; } = true;
    public string FFmpegPath { get; set; } = "ffmpeg";
    public string FFprobePath { get; set; } = "ffprobe";
    public int MaxAttempts { get; set; } = 3;
    public int PollIntervalSeconds { get; set; } = 5;
    public int StuckJobTimeoutMinutes { get; set; } = 90;
    public int JobTimeoutMinutes { get; set; } = 60;
}
