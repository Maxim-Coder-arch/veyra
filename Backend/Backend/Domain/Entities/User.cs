using Backend.Domain.Enums;

namespace Backend.Domain.Entities;

public class User
{
    public Guid Id { get; set; }

    public string Username { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;

    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public string? PasswordHash { get; set; }

    public string? AvatarUrl { get; set; }
    public string? Description { get; set; }

    public bool IsEmailVerified { get; set; }
    public bool IsPhoneVerified { get; set; }

    public UserStatus Status { get; set; } = UserStatus.Active;

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }

    public Channel Channel { get; set; } = null!;
    public UserAvatar? Avatar { get; set; }
    public UserPrivacySettings? PrivacySettings { get; set; }
    public UserNotificationSettings? NotificationSettings { get; set; }
    public UserPreferences? Preferences { get; set; }

    public ICollection<ExternalLogin> ExternalLogins { get; set; } = new List<ExternalLogin>();
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
    public ICollection<EmailChangeRequest> EmailChangeRequests { get; set; } = new List<EmailChangeRequest>();
}
