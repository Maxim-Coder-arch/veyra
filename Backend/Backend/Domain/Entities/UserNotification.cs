using Backend.Domain.Enums;

namespace Backend.Domain.Entities;

public sealed class UserNotification
{
    public Guid Id { get; set; }
    public Guid RecipientId { get; set; }
    public User Recipient { get; set; } = null!;
    public Guid EventId { get; set; }
    public UserNotificationKind Kind { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid? ActorId { get; set; }
    public User? Actor { get; set; }
    public Guid? VideoId { get; set; }
    public Video? Video { get; set; }
    public Guid? CommentId { get; set; }
    public Comment? Comment { get; set; }
    public Guid? ChannelId { get; set; }
    public Channel? Channel { get; set; }

    public bool InApp { get; set; }
    public DateTime? ReadAt { get; set; }
    public DateTime? DeletedAt { get; set; }
    public DateTime? EmailDueAt { get; set; }
    public int EmailAttempts { get; set; }
}
