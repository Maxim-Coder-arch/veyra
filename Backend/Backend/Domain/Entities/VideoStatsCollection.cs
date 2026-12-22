namespace Backend.Domain.Entities;

public sealed class VideoStatsCollection
{
    public const int SingletonId = 1;

    public int Id { get; set; } = SingletonId;
    public DateTime TotalViewsStartedAt { get; set; }
}
