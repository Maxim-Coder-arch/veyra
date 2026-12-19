namespace Backend.Application.Contracts.Comments
{
    public class CommentPageResponse
    {
        public List<CommentResponse> Items { get; set; } = new();
        public string? NextCursor { get; set; }
        public bool HasMore { get; set; }

        // Количество активных (не удалённых) элементов текущего уровня.
        public int TotalCount { get; set; }
    }
}
