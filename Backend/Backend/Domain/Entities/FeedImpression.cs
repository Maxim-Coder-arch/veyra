using Backend.Domain.Enums;

namespace Backend.Domain.Entities;

public class FeedImpression
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid FeedSessionId { get; set; }
    public Guid VideoId { get; set; }
    public Guid? UserId { get; set; }
    public VideoViewSource Source { get; set; } = VideoViewSource.Unknown;
    public int Position { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ClickedAt { get; set; }

    public FeedSession? FeedSession { get; set; }
    public Video? Video { get; set; }
    public User? User { get; set; }
}
