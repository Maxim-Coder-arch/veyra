namespace Backend.Models
{
    public class VideoReaction
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid UserId { get; set; }
        public Guid VideoId { get; set; }

        public bool IsLike { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public User User { get; set; } = null!;
        public Video Video { get; set; } = null!;

    }
}
