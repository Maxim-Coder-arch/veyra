namespace Backend.Domain.Entities;

public class VideoStatsHourly
{
    public Guid VideoId { get; set; }
    public DateTime HourStart { get; set; }
    public int TotalViewsCount { get; set; }
    public int ViewsCount { get; set; }
    public int CompletedViewsCount { get; set; }
    public long WatchSecondsTotal { get; set; }
    public int ImpressionsCount { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Video? Video { get; set; }
}
