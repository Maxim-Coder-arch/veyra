namespace Backend.Application.Contracts.Videos
{
    public class RelatedVideosResponse
    {
        public List<VideoCardResponse> Items { get; set; } = new();
        public string? NextCursor { get; set; }
        public bool HasMore { get; set; }
    }
}
