namespace Backend.Application.Contracts.Videos;

public class ViewProgressRequest
{
    public Guid SessionId { get; set; }
    public int WatchedSeconds { get; set; }
}

public class ViewProgressResponse
{
    public Guid ViewId { get; set; }
    public Guid SessionId { get; set; }
    public int WatchedSeconds { get; set; }
    public bool IsQualified { get; set; }
    public bool IsCompleted { get; set; }
}
