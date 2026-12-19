namespace Backend.Domain.Entities;

/// <summary>Подписка пользователя на канал.</summary>
public class ChannelSubscription
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public Guid ChannelId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public User? User { get; set; }
    public Channel? Channel { get; set; }
}
