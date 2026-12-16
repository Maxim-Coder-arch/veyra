namespace Backend.Domain.Entities;

public class UserAvatar
{
    public Guid UserId { get; set; }
    public byte[] Content { get; set; } = [];
    public string ContentType { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; }

    public User User { get; set; } = null!;
}
