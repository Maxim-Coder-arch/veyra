namespace Backend.Application.Contracts.Comments
{
    public class CreateCommentRequest
    {
        public Guid VideoId { get; set; }
        public string Text { get; set; } = string.Empty;

        // Если задан — создаётся ответ на комментарий того же видео.
        public Guid? ParentCommentId { get; set; }
    }
}
