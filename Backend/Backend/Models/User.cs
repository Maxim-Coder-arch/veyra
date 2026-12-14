using System.Threading.Channels;

namespace Backend.Models;

public class User
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;

    public string Username { get; set; } = string.Empty;
    public string DisplayName {  get; set; } = string.Empty;
    public string? AvatarUrl {  get; set; }
    public string? Description {  get; set; }

    public UserRole Role { get; set; } = UserRole.User;
     
    public UserStatus Status { get; set; } = UserStatus.Active;
    public bool IsEmailVerified { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public Channel? Channel { get; set; }
}

