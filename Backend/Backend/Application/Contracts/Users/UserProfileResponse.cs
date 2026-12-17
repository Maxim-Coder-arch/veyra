namespace Backend.Application.Contracts.Users;

public class UserProfileResponse
{
    public Guid Id { get; set; }

    public string Username { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string? AvatarUrl { get; set; }

    public string? Description { get; set; }

    public DateTime CreatedAt { get; set; }
}
