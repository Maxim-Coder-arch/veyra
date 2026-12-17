using Backend.Application.Common;
using Backend.Application.Contracts.Auth;
using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Helpers;

public class AuthHelper
{
    private readonly ApplicationDbContext _context;

    private readonly IPasswordHasher<User> _passwordHasher;

    private readonly ITokenService _tokenService;

    public AuthHelper(ApplicationDbContext context, IPasswordHasher<User> passwordHasher, ITokenService tokenService)
    {
        _context = context;

        _passwordHasher = passwordHasher;

        _tokenService = tokenService;
    }

    public async Task<OperationResult<AuthSession>> RegisterAsync(RegisterRequest request)
    {
        string email = request.Email.Trim().ToLowerInvariant();

        string username = request.UserName.Trim();

        string displayName;
        if (string.IsNullOrWhiteSpace(request.DisplayName))
        {
            displayName = username;
        }
        else
        {
            displayName = request.DisplayName.Trim();
        }

        string? passwordError = ValidatePassword(request.Password);

        if (passwordError != null)
        {
            return OperationResult<AuthSession>.BadRequest(passwordError);
        }

        if (username.Length < 3 || username.Length > 30)
        {
            return OperationResult<AuthSession>.BadRequest("Имя пользователя должно содержать от 3 до 30 символов");
        }

        if (displayName.Length > 50)
        {
            return OperationResult<AuthSession>.BadRequest("Отображаемое имя должно содержать не более 50 символов");
        }

        if (await _context.User.AnyAsync(u => u.Email != null && u.Email.ToLower() == email))
        {
            return OperationResult<AuthSession>.BadRequest("Пользователь с такой почтой уже существует");
        }

        string normalizedUsername = username.ToLowerInvariant();

        if (await _context.User.AnyAsync(u => u.Username.ToLower() == normalizedUsername))
        {
            return OperationResult<AuthSession>.BadRequest("Пользователь с таким именем уже существует");
        }

        User user = new User
        {
            Id = Guid.NewGuid(),

            Email = email,

            Username = username,

            DisplayName = displayName,

            CreatedAt = DateTime.UtcNow
        };

        user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);

        user.Channel = new Channel
        {
            Id = Guid.NewGuid(),

            UserId = user.Id,

            Name = displayName,

            Slug = normalizedUsername
        };

        RefreshTokenResult issuedRefreshToken = _tokenService.CreateRefreshToken();

        RefreshToken refreshToken = new RefreshToken
        {
            Id = Guid.NewGuid(),

            UserId = user.Id,

            TokenHash = issuedRefreshToken.TokenHash,

            CreatedAt = DateTime.UtcNow,

            ExpiresAt = issuedRefreshToken.ExpiresAt
        };

        _context.User.Add(user);

        _context.RefreshTokens.Add(refreshToken);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return OperationResult<AuthSession>.BadRequest("Пользователь с такими данными уже существует");
        }

        return OperationResult<AuthSession>.Success(CreateSession(user, refreshToken, issuedRefreshToken.Token));
    }

    public async Task<OperationResult<AuthSession>> LoginAsync(LoginRequest request)
    {
        string email = request.Email.Trim().ToLowerInvariant();

        User? user = await _context.User.FirstOrDefaultAsync(u => u.Email != null && u.Email.ToLower() == email);

        if (user == null || user.PasswordHash == null)
        {
            return OperationResult<AuthSession>.Unauthorized("Неверная почта или пароль");
        }

        PasswordVerificationResult verificationResult = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);

        if (verificationResult == PasswordVerificationResult.Failed)
        {
            return OperationResult<AuthSession>.Unauthorized("Неверная почта или пароль");
        }

        RefreshTokenResult issuedRefreshToken = _tokenService.CreateRefreshToken();

        RefreshToken refreshToken = new RefreshToken
        {
            Id = Guid.NewGuid(),

            UserId = user.Id,

            TokenHash = issuedRefreshToken.TokenHash,

            CreatedAt = DateTime.UtcNow,

            ExpiresAt = issuedRefreshToken.ExpiresAt
        };

        user.LastLoginAt = DateTime.UtcNow;

        _context.RefreshTokens.Add(refreshToken);

        await _context.SaveChangesAsync();

        return OperationResult<AuthSession>.Success(CreateSession(user, refreshToken, issuedRefreshToken.Token));
    }

    public async Task<OperationResult<UserResponse>> GetCurrentUserAsync(Guid userId)
    {
        User? user = await _context.User.FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null)
        {
            return OperationResult<UserResponse>.NotFound();
        }

        return OperationResult<UserResponse>.Success(ToUserResponse(user));
    }

    public async Task<OperationResult<AuthSession>> RefreshAsync(string refreshToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return OperationResult<AuthSession>.Unauthorized("Refresh token отсутствует");
        }

        string tokenHash = _tokenService.HashRefreshToken(refreshToken);

        RefreshToken? storedToken = await _context.RefreshTokens.FirstOrDefaultAsync(token => token.TokenHash == tokenHash);

        if (storedToken == null)
        {
            return OperationResult<AuthSession>.Unauthorized("Недействительный refresh token");
        }

        DateTime now = DateTime.UtcNow;

        if (storedToken.RevokedAt != null)
        {
            await RevokeAllUserTokensAsync(storedToken.UserId, now);

            return OperationResult<AuthSession>.Unauthorized("Refresh token уже использован");
        }

        if (storedToken.ExpiresAt <= now)
        {
            storedToken.RevokedAt = now;

            await _context.SaveChangesAsync();

            return OperationResult<AuthSession>.Unauthorized("Срок действия refresh token истёк");
        }

        User? user = await _context.User.FirstOrDefaultAsync(u => u.Id == storedToken.UserId);

        if (user == null)
        {
            storedToken.RevokedAt = now;

            await _context.SaveChangesAsync();

            return OperationResult<AuthSession>.Unauthorized("Пользователь не найден");
        }

        RefreshTokenResult issuedRefreshToken = _tokenService.CreateRefreshToken();

        RefreshToken newRefreshToken = new RefreshToken
        {
            Id = Guid.NewGuid(),

            UserId = user.Id,

            TokenHash = issuedRefreshToken.TokenHash,

            CreatedAt = now,

            ExpiresAt = issuedRefreshToken.ExpiresAt
        };

        storedToken.RevokedAt = now;

        storedToken.ReplacedByTokenId = newRefreshToken.Id;

        _context.RefreshTokens.Add(newRefreshToken);

        await _context.SaveChangesAsync();

        return OperationResult<AuthSession>.Success(CreateSession(user, newRefreshToken, issuedRefreshToken.Token));
    }

    public async Task<OperationResult> LogoutAsync(string? refreshToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return OperationResult.Success("Выход выполнен");
        }

        string tokenHash = _tokenService.HashRefreshToken(refreshToken);

        RefreshToken? storedToken = await _context.RefreshTokens.FirstOrDefaultAsync(token => token.TokenHash == tokenHash);

        if (storedToken != null && storedToken.RevokedAt == null)
        {
            storedToken.RevokedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
        }

        return OperationResult.Success("Выход выполнен");
    }

    private async Task RevokeAllUserTokensAsync(Guid userId, DateTime revokedAt)
    {
        List<RefreshToken> tokens = await _context.RefreshTokens.Where(token => token.UserId == userId && token.RevokedAt == null).ToListAsync();

        foreach (var token in tokens)
        {
            token.RevokedAt = revokedAt;
        }

        await _context.SaveChangesAsync();
    }

    private AuthSession CreateSession(User user, RefreshToken refreshToken, string rawRefreshToken)
    {
        AccessTokenResult accessToken = _tokenService.CreateAccessToken(user);

        return new AuthSession
        {
            Response = new LoginResponse
            {
                AccessToken = accessToken.Token,

                ExpiresAt = accessToken.ExpiresAt,

                User = ToUserResponse(user)
            },

            RefreshToken = rawRefreshToken,

            RefreshTokenExpiresAt = refreshToken.ExpiresAt
        };
    }

    private static UserResponse ToUserResponse(User user)
    {
        return new UserResponse
        {
            Id = user.Id,

            Username = user.Username,

            DisplayName = user.DisplayName,

            Email = user.Email ?? string.Empty,

            AvatarUrl = user.AvatarUrl,

            Description = user.Description,

            CreatedAt = user.CreatedAt
        };
    }

    private static string? ValidatePassword(string password)
    {
        if (password.Length < 15 || password.Length > 128)
        {
            return "Пароль должен содержать от 15 до 128 символов";
        }

        if (!password.Any(char.IsLetter) || !password.Any(char.IsDigit))
        {
            return "Пароль должен содержать буквы и цифры";
        }

        return null;
    }
}