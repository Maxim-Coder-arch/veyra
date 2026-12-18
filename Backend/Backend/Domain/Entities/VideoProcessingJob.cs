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

    // Время последнего захвата задания воркером. Используется для поиска зависших заданий
    // и как токен владения: повторный захват меняет значение и отменяет сохранение старого воркера.
    public DateTime? LockedAt { get; set; }

    public DateTime? CompletedAt { get; set; }

    public Video? Video { get; set; }
}
