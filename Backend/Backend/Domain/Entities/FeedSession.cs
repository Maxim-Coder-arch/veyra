using Backend.Domain.Enums;

namespace Backend.Domain.Entities;

public class FeedSession
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? UserId { get; set; }
    public VideoViewSource Source { get; set; } = VideoViewSource.Feed;
    public HomeFeedMode? HomeMode { get; set; }
    public Guid? HomeCategoryId { get; set; }
    public int NextPosition { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; set; }

    public User? User { get; set; }
    public ICollection<FeedSessionItem> Items { get; set; } = new List<FeedSessionItem>();
}
