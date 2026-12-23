using System.ComponentModel.DataAnnotations;
using Backend.Application.Common;
using Backend.Application.Contracts.Users;
using Backend.Application.Interfaces;
using Backend.Application.Notifications;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Helpers;

public class AccountHelper
{
    public const string DeleteConfirmationPhrase = "DELETE";
    private static readonly TimeSpan EmailChangeTokenLifetime = TimeSpan.FromHours(24);

    private readonly ApplicationDbContext _context;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly ITokenService _tokenService;
    private readonly IEmailSender _emailSender;

    private readonly NotificationPublisher _notifications;

    public AccountHelper(
        ApplicationDbContext context,
        IPasswordHasher<User> passwordHasher,
        ITokenService tokenService,
        IEmailSender emailSender, NotificationPublisher notifications)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
        _emailSender = emailSender;
        _notifications = notifications;
    }

    public async Task<OperationResult<AccountResponse>> GetAccountAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _context.User
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user == null)
        {
            return OperationResult<AccountResponse>.NotFound();
        }

        var now = DateTime.UtcNow;
        var pendingEmail = await _context.EmailChangeRequests
            .AsNoTracking()
            .Where(r => r.UserId == userId && r.UsedAt == null && r.ExpiresAt > now)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => r.NewEmail)
            .FirstOrDefaultAsync(cancellationToken);

        return OperationResult<AccountResponse>.Success(new AccountResponse
        {
            Email = user.Email ?? string.Empty,
            IsEmailVerified = user.IsEmailVerified,
            CreatedAt = user.CreatedAt,
            LastLoginAt = user.LastLoginAt,
            PendingEmail = pendingEmail
        });
    }

    public Task<OperationResult> ChangePasswordAsync(
        Guid userId,
        Guid? currentSessionId,
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default) =>
        UserWriteTransaction.RunAsync(_context, userId,
            () => ChangePasswordCoreAsync(userId, currentSessionId, request, cancellationToken), cancellationToken);

    private async Task<OperationResult> ChangePasswordCoreAsync(
        Guid userId,
        Guid? currentSessionId,
        ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        var passwordError = PasswordPolicy.Validate(request.NewPassword);
        if (passwordError != null)
        {
            return OperationResult.BadRequest(passwordError);
        }

        var user = await _context.User
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user == null || user.PasswordHash == null)
        {
            return OperationResult.NotFound();
        }

        var verification = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.CurrentPassword);
        if (verification == PasswordVerificationResult.Failed)
        {
            return OperationResult.BadRequest("Неверный текущий пароль");
        }

        if (_passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.NewPassword)
            != PasswordVerificationResult.Failed)
        {
            return OperationResult.BadRequest("Новый пароль должен отличаться от текущего");
        }

        user.PasswordHash = _passwordHasher.HashPassword(user, request.NewPassword);
        user.UpdatedAt = DateTime.UtcNow;

        // Смена пароля завершает все остальные сессии, текущая остаётся активной.
        var now = DateTime.UtcNow;
        var otherTokens = await _context.RefreshTokens
            .Where(t => t.UserId == userId &&
                        t.RevokedAt == null &&
                        (currentSessionId == null || t.Id != currentSessionId))
            .ToListAsync(cancellationToken);

        foreach (var token in otherTokens)
        {
            token.RevokedAt = now;
        }

        await _notifications.SystemAsync(userId, UserNotificationKind.PasswordChanged, Guid.NewGuid(), now, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return OperationResult.Success("Пароль изменён");
    }

    public async Task<OperationResult> RequestEmailChangeAsync(
        Guid userId,
        ChangeEmailRequest request,
        CancellationToken cancellationToken = default)
    {
        var newEmail = request.NewEmail.Trim().ToLowerInvariant();

        if (!new EmailAddressAttribute().IsValid(newEmail))
        {
            return OperationResult.BadRequest("Некорректный email");
        }

        var user = await _context.User
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user == null || user.PasswordHash == null)
        {
            return OperationResult.NotFound();
        }

        var verification = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.CurrentPassword);
        if (verification == PasswordVerificationResult.Failed)
        {
            return OperationResult.BadRequest("Неверный пароль");
        }

        if (string.Equals(user.Email, newEmail, StringComparison.OrdinalIgnoreCase))
        {
            return OperationResult.BadRequest("Новый email совпадает с текущим");
        }

        var emailTaken = await _context.User.AnyAsync(
            u => u.Id != userId && u.Email != null && u.Email.ToLower() == newEmail,
            cancellationToken);

        if (emailTaken)
        {
            return OperationResult.Conflict("Пользователь с такой почтой уже существует");
        }

        var issuedToken = _tokenService.CreateSecureToken(EmailChangeTokenLifetime);
        var now = DateTime.UtcNow;

        // Сначала сохраняем запрос (и гасим прежние ожидающие), только потом отправляем письмо:
        // если отправка не удалась, в базе не останется активного токена, а ответ будет 503.
        var pendingRequests = await _context.EmailChangeRequests
            .Where(r => r.UserId == userId && r.UsedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var pending in pendingRequests)
        {
            pending.UsedAt = now;
        }

        var changeRequest = new EmailChangeRequest
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            NewEmail = newEmail,
            TokenHash = issuedToken.TokenHash,
            CreatedAt = now,
            ExpiresAt = issuedToken.ExpiresAt
        };

        _context.EmailChangeRequests.Add(changeRequest);
        await _context.SaveChangesAsync(cancellationToken);

        var emailMessage = new EmailMessage
        {
            To = newEmail,
            Subject = "Veyra — подтверждение смены email",
            TextBody =
                "Здравствуйте!\n\n" +
                "Вы запросили смену email в аккаунте Veyra.\n" +
                $"Код подтверждения: {issuedToken.Token}\n" +
                $"Он действует до {issuedToken.ExpiresAt:u}.\n\n" +
                "Если вы не запрашивали смену email, просто проигнорируйте это письмо."
        };

        var sent = await _emailSender.SendAsync(emailMessage, cancellationToken);
        if (!sent)
        {
            // Письмо не ушло — удаляем неотправленный запрос, чтобы токен не остался валидным.
            _context.EmailChangeRequests.Remove(changeRequest);
            await _context.SaveChangesAsync(CancellationToken.None);

            return OperationResult.ServiceUnavailable(
                "Отправка писем не настроена. Обратитесь к администратору сервиса.");
        }

        return OperationResult.Success("Письмо с подтверждением отправлено на новый адрес");
    }

    public async Task<OperationResult<AccountResponse>> ConfirmEmailChangeAsync(
        Guid userId,
        ConfirmEmailChangeRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Token))
        {
            return OperationResult<AccountResponse>.BadRequest("Введите токен подтверждения");
        }

        var tokenHash = _tokenService.HashRefreshToken(request.Token.Trim());
        var changeRequest = await _context.EmailChangeRequests
            .FirstOrDefaultAsync(r => r.TokenHash == tokenHash, cancellationToken);

        // Токен чужого пользователя неотличим от недействительного.
        if (changeRequest == null || changeRequest.UserId != userId)
        {
            return OperationResult<AccountResponse>.BadRequest("Токен подтверждения недействителен");
        }

        if (changeRequest.UsedAt != null)
        {
            return OperationResult<AccountResponse>.BadRequest("Токен подтверждения уже использован");
        }

        var now = DateTime.UtcNow;
        if (changeRequest.ExpiresAt <= now)
        {
            return OperationResult<AccountResponse>.BadRequest("Срок действия токена подтверждения истёк");
        }

        var user = await _context.User
            .FirstOrDefaultAsync(u => u.Id == changeRequest.UserId, cancellationToken);

        if (user == null)
        {
            return OperationResult<AccountResponse>.BadRequest("Пользователь не найден");
        }

        var emailTaken = await _context.User.AnyAsync(
            u => u.Id != user.Id && u.Email != null && u.Email.ToLower() == changeRequest.NewEmail,
            cancellationToken);

        if (emailTaken)
        {
            return OperationResult<AccountResponse>.Conflict("Пользователь с такой почтой уже существует");
        }

        user.Email = changeRequest.NewEmail;
        user.IsEmailVerified = true;
        user.UpdatedAt = now;

        var otherRequests = await _context.EmailChangeRequests
            .Where(r => r.UserId == user.Id && r.UsedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var pending in otherRequests)
        {
            pending.UsedAt = now;
        }

        await _notifications.SystemAsync(user.Id, UserNotificationKind.EmailChanged, changeRequest.Id, now, cancellationToken);
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return OperationResult<AccountResponse>.Conflict("Токен подтверждения уже использован");
        }
        catch (DbUpdateException)
        {
            return OperationResult<AccountResponse>.Conflict("Пользователь с такой почтой уже существует");
        }

        return OperationResult<AccountResponse>.Success(new AccountResponse
        {
            Email = user.Email ?? string.Empty,
            IsEmailVerified = user.IsEmailVerified,
            CreatedAt = user.CreatedAt,
            LastLoginAt = user.LastLoginAt,
            PendingEmail = null
        });
    }

    public async Task<OperationResult<List<SessionResponse>>> GetSessionsAsync(
        Guid userId,
        Guid? currentSessionId,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var tokens = await _context.RefreshTokens
            .AsNoTracking()
            .Where(t => t.UserId == userId && t.RevokedAt == null && t.ExpiresAt > now)
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => new SessionResponse
            {
                Id = t.Id,
                CreatedAt = t.CreatedAt,
                ExpiresAt = t.ExpiresAt,
                UserAgent = t.UserAgent,
                IpAddress = t.IpAddress,
                IsCurrent = currentSessionId != null && t.Id == currentSessionId
            })
            .ToListAsync(cancellationToken);

        return OperationResult<List<SessionResponse>>.Success(tokens);
    }

    public async Task<OperationResult<SessionsRevokedResponse>> RevokeOtherSessionsAsync(
        Guid userId,
        Guid? currentSessionId,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var tokens = await _context.RefreshTokens
            .Where(t => t.UserId == userId &&
                        t.RevokedAt == null &&
                        (currentSessionId == null || t.Id != currentSessionId))
            .ToListAsync(cancellationToken);

        foreach (var token in tokens)
        {
            token.RevokedAt = now;
        }

        await _context.SaveChangesAsync(cancellationToken);

        return OperationResult<SessionsRevokedResponse>.Success(new SessionsRevokedResponse
        {
            RevokedCount = tokens.Count
        });
    }

    public Task<OperationResult> DeleteAccountAsync(
        Guid userId,
        DeleteAccountRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!string.Equals(request.Confirmation?.Trim(), DeleteConfirmationPhrase, StringComparison.Ordinal))
        {
            return Task.FromResult(OperationResult.BadRequest($"Для подтверждения удаления введите {DeleteConfirmationPhrase}"));
        }

        return UserWriteTransaction.RunAsync(
            _context, userId, () => DeleteAccountCoreAsync(userId, request.Password, cancellationToken), cancellationToken);
    }

    private async Task<OperationResult> DeleteAccountCoreAsync(
        Guid userId,
        string password,
        CancellationToken cancellationToken)
    {
        var user = await _context.User
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user == null || user.PasswordHash == null)
        {
            return OperationResult.NotFound();
        }

        var verification = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);
        if (verification == PasswordVerificationResult.Failed)
        {
            return OperationResult.BadRequest("Неверный пароль");
        }

        // Видео автора и все комментарии к ним (включая комментарии других пользователей).
        var videoIds = await _context.Videos
            .Where(v => v.AuthorId == userId)
            .Select(v => v.Id)
            .ToListAsync(cancellationToken);

        if (videoIds.Count > 0)
        {
            var videoCommentIds = await _context.Comments
                .Where(c => videoIds.Contains(c.VideoId))
                .Select(c => c.Id)
                .ToListAsync(cancellationToken);
            await CommentCleanupHelper.RemoveBranchesAsync(_context, videoCommentIds, cancellationToken);

            var videoReactions = await _context.VideoReactions
                .Where(r => videoIds.Contains(r.VideoId))
                .ToListAsync(cancellationToken);
            if (videoReactions.Count > 0)
            {
                _context.VideoReactions.RemoveRange(videoReactions);
            }

            var videos = await _context.Videos
                .Where(v => videoIds.Contains(v.Id))
                .ToListAsync(cancellationToken);
            _context.Videos.RemoveRange(videos);
        }

        // Комментарии автора к чужим видео (вместе с ветками ответов и реакциями).
        var ownCommentIds = await _context.Comments
            .Where(c => c.AuthorId == userId)
            .Select(c => c.Id)
            .ToListAsync(cancellationToken);
        await CommentCleanupHelper.RemoveBranchesAsync(_context, ownCommentIds, cancellationToken);

        // Реакции автора на чужие комментарии, подписки и подписчики канала.
        var ownCommentReactions = await _context.CommentReactions
            .Where(r => r.UserId == userId)
            .ToListAsync(cancellationToken);
        if (ownCommentReactions.Count > 0)
        {
            _context.CommentReactions.RemoveRange(ownCommentReactions);
        }

        var ownVideoReactions = await _context.VideoReactions
            .Where(r => r.UserId == userId)
            .ToListAsync(cancellationToken);
        if (ownVideoReactions.Count > 0)
        {
            _context.VideoReactions.RemoveRange(ownVideoReactions);
        }

        var channels = await _context.Channels
            .Where(c => c.UserId == userId)
            .ToListAsync(cancellationToken);
        var channelIds = channels.Select(channel => channel.Id).ToHashSet();

        var subscriptions = await _context.ChannelSubscriptions
            .Where(item => item.UserId == userId || channelIds.Contains(item.ChannelId))
            .ToListAsync(cancellationToken);
        var history = await _context.ChannelSubscriptionEvents
            .Where(item => item.UserId == userId || channelIds.Contains(item.ChannelId))
            .ToListAsync(cancellationToken);

        foreach (var item in history)
        {
            if (channelIds.Contains(item.ChannelId))
            {
                _context.ChannelSubscriptionEvents.Remove(item);
            }
            else
            {
                item.UserId = null;
            }
        }

        var unsubscribedAt = DateTime.UtcNow;
        foreach (var subscription in subscriptions)
        {
            if (!channelIds.Contains(subscription.ChannelId))
            {
                _context.ChannelSubscriptionEvents.Add(new ChannelSubscriptionEvent
                {
                    Id = Guid.NewGuid(),
                    ChannelId = subscription.ChannelId,
                    EventType = ChannelSubscriptionEventType.Unsubscribe,
                    CreatedAt = unsubscribedAt
                });
            }

            _context.ChannelSubscriptions.Remove(subscription);
        }

        foreach (var channel in channels)
        {
            var images = await _context.ChannelImages
                .Where(i => i.ChannelId == channel.Id)
                .ToListAsync(cancellationToken);
            _context.ChannelImages.RemoveRange(images);
        }

        _context.Channels.RemoveRange(channels);

        var avatar = await _context.UserAvatars
            .FirstOrDefaultAsync(a => a.UserId == userId, cancellationToken);
        if (avatar != null)
        {
            _context.UserAvatars.Remove(avatar);
        }

        var refreshTokens = await _context.RefreshTokens
            .Where(t => t.UserId == userId)
            .ToListAsync(cancellationToken);
        _context.RefreshTokens.RemoveRange(refreshTokens);

        var externalLogins = await _context.ExternalLogins
            .Where(l => l.UserId == userId)
            .ToListAsync(cancellationToken);
        _context.ExternalLogins.RemoveRange(externalLogins);

        var emailRequests = await _context.EmailChangeRequests
            .Where(r => r.UserId == userId)
            .ToListAsync(cancellationToken);
        _context.EmailChangeRequests.RemoveRange(emailRequests);

        var privacy = await _context.UserPrivacySettings
            .FirstOrDefaultAsync(s => s.UserId == userId, cancellationToken);
        if (privacy != null)
        {
            _context.UserPrivacySettings.Remove(privacy);
        }

        var notifications = await _context.UserNotificationSettings
            .FirstOrDefaultAsync(s => s.UserId == userId, cancellationToken);
        if (notifications != null)
        {
            _context.UserNotificationSettings.Remove(notifications);
        }

        var preferences = await _context.UserPreferences
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (preferences != null)
        {
            _context.UserPreferences.Remove(preferences);
        }

        _context.User.Remove(user);
        await _context.SaveChangesAsync(cancellationToken);

        return OperationResult.Success("Аккаунт удалён");
    }
}
