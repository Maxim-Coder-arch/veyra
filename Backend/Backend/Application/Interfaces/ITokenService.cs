using Backend.Domain.Entities;

namespace Backend.Application.Interfaces;

public interface ITokenService
{
    AccessTokenResult CreateAccessToken(User user, Guid? sessionId = null);
    RefreshTokenResult CreateRefreshToken();
    SecureTokenResult CreateSecureToken(TimeSpan lifetime);
    string HashRefreshToken(string token);
}

public class AccessTokenResult
{
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
}

public class RefreshTokenResult
{
    public string Token { get; set; } = string.Empty;
    public string TokenHash { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
}

public class SecureTokenResult
{
    public string Token { get; set; } = string.Empty;
    public string TokenHash { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
}
