using Backend.Application.Common;
using Backend.Application.Contracts.Auth;
using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Helpers;

public class AuthHelper
{
    private readonly ApplicationDbContext _context;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly ITokenService _tokenService;

    public AuthHelper(
        ApplicationDbContext context,
        IPasswordHasher<User> passwordHasher,
        ITokenService tokenService)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
    }

    public async Task<OperationResult<AuthSession>> RegisterAsync(RegisterRequest request, SessionInfo? session = null)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var username = request.UserName.Trim();
        var displayName = string.IsNullOrWhiteSpace(request.DisplayName)
            ? username
            : request.DisplayName.Trim();

        var passwordError = PasswordPolicy.Validate(request.Password);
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

        var normalizedUsername = username.ToLowerInvariant();
        if (await _context.User.AnyAsync(u => u.Username.ToLower() == normalizedUsername))
        {
            return OperationResult<AuthSession>.BadRequest("Пользователь с таким именем уже существует");
        }

        var user = new User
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

        user.PrivacySettings = UserPrivacySettings.CreateDefault(user.Id);
        user.NotificationSettings = UserNotificationSettings.CreateDefault(user.Id);
        user.Preferences = UserPreferences.CreateDefault(user.Id);

        var issuedRefreshToken = _tokenService.CreateRefreshToken();
        var refreshToken = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = issuedRefreshToken.TokenHash,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = issuedRefreshToken.ExpiresAt,
            UserAgent = Truncate(session?.UserAgent, 512),
            IpAddress = Truncate(session?.IpAddress, 64)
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

        return OperationResult<AuthSession>.Success(
            CreateSession(user, refreshToken, issuedRefreshToken.Token));
    }

    public async Task<OperationResult<AuthSession>> LoginAsync(LoginRequest request, SessionInfo? session = null)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _context.User
            .FirstOrDefaultAsync(u => u.Email != null && u.Email.ToLower() == email);

        if (user == null || user.PasswordHash == null)
        {
            return OperationResult<AuthSession>.Unauthorized("Неверная почта или пароль");
        }

        var verificationResult = _passwordHasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            request.Password);

        if (verificationResult == PasswordVerificationResult.Failed)
        {
            return OperationResult<AuthSession>.Unauthorized("Неверная почта или пароль");
        }

        var statusError = GetStatusError(user);
        if (statusError != null)
        {
            return OperationResult<AuthSession>.Unauthorized(statusError);
        }

        var issuedRefreshToken = _tokenService.CreateRefreshToken();
        var refreshToken = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = issuedRefreshToken.TokenHash,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = issuedRefreshToken.ExpiresAt,
            UserAgent = Truncate(session?.UserAgent, 512),
            IpAddress = Truncate(session?.IpAddress, 64)
        };

        user.LastLoginAt = DateTime.UtcNow;
        _context.RefreshTokens.Add(refreshToken);
        await _context.SaveChangesAsync();

        return OperationResult<AuthSession>.Success(
            CreateSession(user, refreshToken, issuedRefreshToken.Token));
    }

    public async Task<OperationResult<UserResponse>> GetCurrentUserAsync(Guid userId)
    {
        var user = await _context.User
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null)
        {
            return OperationResult<UserResponse>.NotFound();
        }

        return OperationResult<UserResponse>.Success(ToUserResponse(user));
    }

    public async Task<OperationResult<AuthSession>> RefreshAsync(string refreshToken, SessionInfo? session = null)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return OperationResult<AuthSession>.Unauthorized("Refresh token отсутствует");
        }

        var tokenHash = _tokenService.HashRefreshToken(refreshToken);
        var storedToken = await _context.RefreshTokens
            .FirstOrDefaultAsync(token => token.TokenHash == tokenHash);

        if (storedToken == null)
        {
            return OperationResult<AuthSession>.Unauthorized("Недействительный refresh token");
        }

        var now = DateTime.UtcNow;

        if (storedToken.RevokedAt != null)
        {
            await RevokeAllUserTokensAsync(storedToken.UserId, now);
            return OperationResult<AuthSession>.Unauthorized("Refresh token уже использован");
        }

        if (storedToken.ExpiresAt <= now)
        {
            storedToken.RevokedAt = now;
            await TrySaveChangesAsync();
            return OperationResult<AuthSession>.Unauthorized("Срок действия refresh token истёк");
        }

        var user = await _context.User
            .FirstOrDefaultAsync(u => u.Id == storedToken.UserId);

        if (user == null)
        {
            storedToken.RevokedAt = now;
            await TrySaveChangesAsync();
            return OperationResult<AuthSession>.Unauthorized("Пользователь не найден");
        }

        var statusError = GetStatusError(user);
        if (statusError != null)
        {
            await RevokeAllUserTokensAsync(user.Id, now);
            return OperationResult<AuthSession>.Unauthorized(statusError);
        }

        var issuedRefreshToken = _tokenService.CreateRefreshToken();
        var newRefreshToken = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = issuedRefreshToken.TokenHash,
            CreatedAt = now,
            ExpiresAt = issuedRefreshToken.ExpiresAt,
            UserAgent = Truncate(session?.UserAgent, 512) ?? Truncate(storedToken.UserAgent, 512),
            IpAddress = Truncate(session?.IpAddress, 64) ?? Truncate(storedToken.IpAddress, 64)
        };

        storedToken.RevokedAt = now;
        storedToken.ReplacedByTokenId = newRefreshToken.Id;
        _context.RefreshTokens.Add(newRefreshToken);

        // Атомарная ротация: UPDATE срабатывает только если RevokedAt всё ещё NULL
        // (RevokedAt — токен конкурентности), а новый токен добавляется в той же транзакции.
        // Если параллельный запрос успел раньше, считаем токен повторно использованным.
        if (!await TrySaveChangesAsync())
        {
            await RevokeAllUserTokensAsync(storedToken.UserId, now);
            return OperationResult<AuthSession>.Unauthorized("Refresh token уже использован");
        }

        return OperationResult<AuthSession>.Success(
            CreateSession(user, newRefreshToken, issuedRefreshToken.Token));
    }

    public async Task<OperationResult> LogoutAsync(string? refreshToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return OperationResult.Success("Выход выполнен");
        }

        var tokenHash = _tokenService.HashRefreshToken(refreshToken);
        var storedToken = await _context.RefreshTokens
            .FirstOrDefaultAsync(token => token.TokenHash == tokenHash);

        if (storedToken != null && storedToken.RevokedAt == null)
        {
            storedToken.RevokedAt = DateTime.UtcNow;

            // Если токен уже отозван параллельным запросом, выход всё равно выполнен.
            await TrySaveChangesAsync();
        }

        return OperationResult.Success("Выход выполнен");
    }

    /// <summary>
    /// Завершает сессию по её id (sid из access-токена), если refresh-токен не передан.
    /// </summary>
    public async Task<OperationResult> LogoutSessionAsync(Guid userId, Guid sessionId)
    {
        var storedToken = await _context.RefreshTokens
            .FirstOrDefaultAsync(token => token.Id == sessionId && token.UserId == userId);

        if (storedToken != null && storedToken.RevokedAt == null)
        {
            storedToken.RevokedAt = DateTime.UtcNow;
            await TrySaveChangesAsync();
        }

        return OperationResult.Success("Выход выполнен");
    }

    private async Task RevokeAllUserTokensAsync(Guid userId, DateTime revokedAt)
    {
        var tokens = await _context.RefreshTokens
            .Where(token => token.UserId == userId && token.RevokedAt == null)
            .ToListAsync();

        foreach (var token in tokens)
        {
            token.RevokedAt = revokedAt;
        }

        await TrySaveChangesAsync();
    }

    /// <summary>
    /// Сохраняет изменения; при конфликте конкурентности (токен уже изменён другим запросом)
    /// откатывает отслеживаемые изменения и возвращает false.
    /// </summary>
    private async Task<bool> TrySaveChangesAsync()
    {
        try
        {
            await _context.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            _context.ChangeTracker.Clear();
            return false;
        }
    }

    private static string? GetStatusError(User user)
    {
        return user.Status switch
        {
            UserStatus.Active => null,
            UserStatus.Banned => "Учётная запись заблокирована",
            _ => "Неверная почта или пароль"
        };
    }

    private AuthSession CreateSession(User user, RefreshToken refreshToken, string rawRefreshToken)
    {
        var accessToken = _tokenService.CreateAccessToken(user, refreshToken.Id);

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

    private static string? Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }
}
