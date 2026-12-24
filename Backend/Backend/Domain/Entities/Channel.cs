namespace Backend.Domain.Entities;

public class Channel
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? AvatarUrl { get; set; }
    public string? BannerUrl { get; set; }

    public User? User { get; set; } = null!;
    public ICollection<ChannelImage> Images { get; set; } = new List<ChannelImage>();
    public ICollection<Video> Videos { get; set; } = new List<Video>();
    public ICollection<ChannelSubscription> Subscriptions { get; set; } = new List<ChannelSubscription>();
}
