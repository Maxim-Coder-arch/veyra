namespace Backend.Domain.Entities;

public class FeedSessionItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid FeedSessionId { get; set; }
    public Guid VideoId { get; set; }
    public int Position { get; set; }

    public FeedSession? FeedSession { get; set; }
    public Video? Video { get; set; }
}
