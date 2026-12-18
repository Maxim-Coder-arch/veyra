namespace Backend.Application.Contracts.Videos;

public class VideoFeedItemResponse
{
    public int Position { get; set; }
    public VideoCardResponse Video { get; set; } = new();
}

public class VideoFeedResponse
{
    public List<VideoFeedItemResponse> Items { get; set; } = new();
    public string? NextCursor { get; set; }
    public bool HasMore { get; set; }
    public Guid FeedSessionId { get; set; }
}
