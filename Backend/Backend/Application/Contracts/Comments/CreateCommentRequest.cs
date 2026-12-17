namespace Backend.Application.Contracts.Comments
{
    public class CreateCommentRequest
    {
        public Guid VideoId { get; set; }

        public string Text { get; set; } = string.Empty;
    }
}
