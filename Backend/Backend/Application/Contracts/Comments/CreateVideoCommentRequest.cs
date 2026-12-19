namespace Backend.Application.Contracts.Comments
{
    /// <summary>Создание корневого комментария к видео.</summary>
    public class CreateVideoCommentRequest
    {
        public string Text { get; set; } = string.Empty;
    }

    /// <summary>Создание ответа на комментарий.</summary>
    public class CreateCommentReplyRequest
    {
        public string Text { get; set; } = string.Empty;
    }

    public class UpdateCommentRequest
    {
        public string Text { get; set; } = string.Empty;
    }

    public class CommentReactionRequest
    {
        public bool? IsLike { get; set; }
    }
}
