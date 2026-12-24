using Backend.Domain.Enums;

namespace Backend.Domain.Entities;

public class VideoView
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid VideoId { get; set; }

    // null — анонимный просмотр.
    public Guid? UserId { get; set; }
    public Guid? AnonymousViewerId { get; set; }

    public Guid? SessionId { get; set; }

    public DateTime ViewedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastProgressAt { get; set; }
    public DateTime? QualifiedAt { get; set; }

    public int WatchedSeconds { get; set; }
    public int ToleranceUsedSeconds { get; set; }
    public bool IsCompleted { get; set; }
    public bool IsQualified { get; set; }

    public VideoViewSource Source { get; set; } = VideoViewSource.Unknown;

    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }

    public Video? Video { get; set; }
    public User? User { get; set; }
}
