namespace Backend.Application.Contracts.Users;

public class AccountResponse
{
    public string Email { get; set; } = string.Empty;
    public bool IsEmailVerified { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public string? PendingEmail { get; set; }
}
