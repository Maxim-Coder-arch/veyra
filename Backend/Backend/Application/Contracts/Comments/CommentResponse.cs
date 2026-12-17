namespace Backend.Application.Contracts.Comments
{
    public class CommentResponse
    {
        public Guid Id { get; set; }

        public Guid AuthorId { get; set; }
        public Guid VideoId { get; set; }

        public Guid? ParentCommentId { get; set; }
        public int Depth { get; set; }

        public string Text { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}
