using Backend.Domain.Enums;

namespace Backend.Domain.Entities;

public class VideoPlaybackSession
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid VideoId { get; set; }
    public Guid? UserId { get; set; }
    public Guid? AnonymousViewerId { get; set; }
    public VideoViewSource Source { get; set; } = VideoViewSource.Unknown;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; set; }

    public Video? Video { get; set; }
    public User? User { get; set; }
}
