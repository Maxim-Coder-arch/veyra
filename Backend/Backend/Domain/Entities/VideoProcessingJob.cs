using Backend.Domain.Enums;

namespace Backend.Domain.Entities;

public class VideoProcessingJob
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid VideoId { get; set; }

    public VideoProcessingStatus Status { get; set; } = VideoProcessingStatus.Pending;

    public int Attempts { get; set; }
    public string? ErrorMessage { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    public Video? Video { get; set; }
}
