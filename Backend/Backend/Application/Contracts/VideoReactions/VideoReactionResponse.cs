namespace Backend.Application.Contracts.VideoReactions;

public class VideoReactionResponse
{
    public Guid Id { get; set; }
    public Guid VideoId { get; set; }

    public bool IsLike { get; set; }
    public DateTime CreatedAt { get; set; }
}
