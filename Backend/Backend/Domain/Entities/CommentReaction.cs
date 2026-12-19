namespace Backend.Domain.Entities;

/// <summary>Реакция пользователя на комментарий (Like/Dislike). Отдельная от реакций на видео модель.</summary>
public class CommentReaction
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CommentId { get; set; }
    public Guid UserId { get; set; }

    public bool IsLike { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Comment? Comment { get; set; }
    public User? User { get; set; }
}
