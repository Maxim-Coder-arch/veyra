using Backend.Domain.Enums;

namespace Backend.Domain.Entities;

public sealed class ChannelSubscriptionEvent
{
    public Guid Id { get; set; }
    public Guid? UserId { get; set; }
    public Guid ChannelId { get; set; }
    public ChannelSubscriptionEventType EventType { get; set; }
    public DateTime CreatedAt { get; set; }
}
