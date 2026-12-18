namespace Backend.Application.Contracts.Videos;

public class VideoStatsResponse
{
    public Guid VideoId { get; set; }
    public VideoStatsTotalsResponse Total { get; set; } = new();
    public VideoStatsIntervalsResponse Intervals { get; set; } = new();
}

public class VideoStatsTotalsResponse
{
    public long ViewsCount { get; set; }
    public int UniqueViewersCount { get; set; }
    public int LikesCount { get; set; }
    public int DislikesCount { get; set; }
    public int CommentsCount { get; set; }
    public long ImpressionsCount { get; set; }
    public double AverageWatchDuration { get; set; }
    public double CompletionRate { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class VideoStatsIntervalsResponse
{
    public VideoStatsIntervalResponse Hour { get; set; } = new();
    public VideoStatsIntervalResponse Day { get; set; } = new();
    public VideoStatsIntervalResponse Week { get; set; } = new();
    public VideoStatsIntervalResponse Month { get; set; } = new();
}

public class VideoStatsIntervalResponse
{
    public long ViewsCount { get; set; }
    public int UniqueViewersCount { get; set; }
    public long ImpressionsCount { get; set; }
    public double AverageWatchDuration { get; set; }
    public double CompletionRate { get; set; }
}
