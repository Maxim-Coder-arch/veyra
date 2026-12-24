namespace Backend.Application.Contracts.Comments
{
    public class CommentResponse
    {
        public Guid Id { get; set; }

        public Guid VideoId { get; set; }

        public Guid? ParentCommentId { get; set; }
        public int Depth { get; set; }

        public string Text { get; set; } = string.Empty;
        public bool IsDeleted { get; set; }

        public Guid AuthorId { get; set; }
        public string AuthorName { get; set; } = string.Empty;
        public Guid? AuthorChannelId { get; set; }
        public string AuthorChannelName { get; set; } = string.Empty;
        public string? AuthorAvatarUrl { get; set; }
        public bool IsVideoAuthor { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        // Активные (не удалённые) прямые ответы.
        public int RepliesCount { get; set; }
        public int LikesCount { get; set; }
        public int DislikesCount { get; set; }

        // true — лайк, false — дизлайк, null — реакции нет или зритель анонимный.
        public bool? CurrentUserReaction { get; set; }
    }
}
