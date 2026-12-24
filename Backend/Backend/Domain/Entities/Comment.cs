namespace Backend.Domain.Entities;

public class Comment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AuthorId { get; set; }
    public Guid VideoId { get; set; }

    public Guid? ParentCommentId { get; set; }

    // 0 — корневой комментарий, 1 и выше — уровни ответов. Глубина вычисляется сервером по родителю.
    public int Depth { get; set; }

    public string Text { get; set; } = string.Empty;

    /// <summary>Мягкое удаление: запись и ветка ответов сохраняются, текст очищается.</summary>
    public bool IsDeleted { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public User? Author { get; set; } = null!;
    public Video? Video { get; set; } = null!;
    public Comment? ParentComment { get; set; }
    public ICollection<Comment> Replies { get; set; } = new List<Comment>();
    public ICollection<CommentReaction> Reactions { get; set; } = new List<CommentReaction>();
}
