using Backend.Application.Interfaces;
using Backend.Application.Notifications;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Notifications;

internal sealed class NotificationEmailDispatcher(
    ApplicationDbContext db, IEmailSender sender, ILogger<NotificationEmailDispatcher> logger)
{
    internal const int MaximumAttempts = 5;
    private static readonly TimeSpan LeaseDuration = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan DeliveryTimeout = TimeSpan.FromSeconds(20);

    internal async Task DeliverDueAsync(CancellationToken token)
    {
        var now = DateTime.UtcNow;
        var due = await db.UserNotifications.AsNoTracking()
            .Where(item => item.EmailDueAt <= now)
            .OrderBy(item => item.EmailDueAt).ThenBy(item => item.Id)
            .Take(25).Select(item => new Delivery(item.Id, item.EmailDueAt!.Value, item.EmailAttempts)).ToListAsync(token);
        foreach (var delivery in due)
        {
            token.ThrowIfCancellationRequested();
            await DeliverAsync(delivery, token);
        }
    }

    private async Task DeliverAsync(Delivery delivery, CancellationToken token)
    {
        var leaseUntil = DateTime.UtcNow + LeaseDuration;
        if (!await ReplaceLeaseAsync(delivery, leaseUntil, delivery.Attempts, token)) return;

        var claimed = delivery with { Due = leaseUntil };
        var mail = await NotificationPolicy.Visible(db.UserNotifications.AsNoTracking())
            .Where(item => item.Id == delivery.Id && item.Recipient.Status == UserStatus.Active &&
                item.Recipient.IsEmailVerified && item.Recipient.Email != null)
            .Select(item => new
            {
                item.Kind, item.Recipient.Email,
                Settings = item.Recipient.NotificationSettings
            })
            .SingleOrDefaultAsync(token);

        if (delivery.Attempts >= MaximumAttempts || mail?.Settings is not { EmailNotifications: true } settings ||
            !NotificationPolicy.Allows(settings, mail.Kind))
        {
            await ReplaceLeaseAsync(claimed, null, delivery.Attempts, token);
            return;
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(DeliveryTimeout);
        var sent = false;
        try
        {
            var subject = Subject(mail.Kind);
            sent = await sender.SendAsync(new EmailMessage
            {
                To = mail.Email!,
                Subject = subject,
                TextBody = $"{subject}. Откройте Veyra, чтобы узнать подробности."
            }, timeout.Token);
        }
        catch (Exception exception) when (!token.IsCancellationRequested)
        {
            logger.LogWarning("Notification email {NotificationId} failed with {ErrorType}.",
                delivery.Id, exception.GetType().Name);
        }

        var attempts = delivery.Attempts + 1;
        DateTime? next = sent || attempts >= MaximumAttempts
            ? null : DateTime.UtcNow.AddMinutes(Math.Pow(2, attempts - 1));
        await ReplaceLeaseAsync(claimed, next, attempts, token);
    }

    private async Task<bool> ReplaceLeaseAsync(Delivery expected, DateTime? due, int attempts, CancellationToken token)
    {
        var query = db.UserNotifications.Where(item => item.Id == expected.Id &&
            item.EmailDueAt == expected.Due && item.EmailAttempts == expected.Attempts);
        if (db.Database.IsRelational())
        {
            return await query.ExecuteUpdateAsync(setters => setters
                .SetProperty(item => item.EmailDueAt, due)
                .SetProperty(item => item.EmailAttempts, attempts), token) == 1;
        }

        var row = await query.SingleOrDefaultAsync(token);
        if (row == null) return false;
        row.EmailDueAt = due;
        row.EmailAttempts = attempts;
        await db.SaveChangesAsync(token);
        return true;
    }

    private static string Subject(UserNotificationKind kind) => kind switch
    {
        UserNotificationKind.NewVideo => "Новое видео в подписках",
        UserNotificationKind.CommentReply => "Ответ на ваш комментарий",
        UserNotificationKind.Mention => "Вас упомянули в комментарии",
        UserNotificationKind.NewSubscriber => "Новый подписчик",
        UserNotificationKind.PasswordChanged => "Пароль аккаунта изменён",
        _ => "Адрес электронной почты изменён"
    };

    private sealed record Delivery(Guid Id, DateTime Due, int Attempts);
}
