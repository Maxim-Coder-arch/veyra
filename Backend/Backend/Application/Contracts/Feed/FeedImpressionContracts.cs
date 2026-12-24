namespace Backend.Application.Contracts.Feed;

public class FeedImpressionItemRequest
{
    public Guid VideoId { get; set; }
    public int Position { get; set; }
}

public class RecordFeedImpressionsRequest
{
    public Guid FeedSessionId { get; set; }
    public List<FeedImpressionItemRequest> Items { get; set; } = new();
}

public class RecordFeedImpressionsResponse
{
    public int AcceptedCount { get; set; }
    public int IgnoredCount { get; set; }
}

public class RecordFeedClickRequest
{
    public Guid FeedSessionId { get; set; }
    public Guid VideoId { get; set; }
}

public class RecordFeedClickResponse
{
    public bool Recorded { get; set; }
}
