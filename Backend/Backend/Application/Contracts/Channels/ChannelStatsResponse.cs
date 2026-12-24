namespace Backend.Application.Contracts.Channels;

public class ChannelStatsResponse
{
    public int VideosCount { get; set; }
    public long TotalViews { get; set; }
    public int CommentsCount { get; set; }
    public double AverageViews { get; set; }
}
