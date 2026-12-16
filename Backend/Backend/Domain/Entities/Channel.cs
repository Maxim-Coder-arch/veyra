namespace Backend.Domain.Entities;

public class Channel
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }

    public User? User { get; set; } = null!;
}
