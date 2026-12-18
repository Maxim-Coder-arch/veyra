namespace Backend.Application.Common;

public sealed class FeedSettings
{
    public const string SectionName = "Feed";

    public int SessionLifetimeMinutes { get; set; } = 60;
    public int DefaultLimit { get; set; } = 20;
    public int MaxLimit { get; set; } = 50;
}
