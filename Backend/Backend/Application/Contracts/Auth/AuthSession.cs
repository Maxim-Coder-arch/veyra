namespace Backend.Application.Contracts.Auth;

public class AuthSession
{
    public LoginResponse Response { get; set; } = null!;

    public string RefreshToken { get; set; } = string.Empty;

    public DateTime RefreshTokenExpiresAt { get; set; }
}
