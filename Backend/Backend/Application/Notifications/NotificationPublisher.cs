using System.Text.RegularExpressions;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Notifications;

/// <summary>Stages delivery records in the same unit of work as the source event.</summary>
public sealed partial class NotificationPublisher(ApplicationDbContext db)
{
    internal async Task VideoPublishedAsync(Video video, DateTime now, CancellationToken token)
    {
        if (video.PublicationNotificationAt != null || video.Status != VideoStatus.Ready ||
            video.Visibility != VideoVisibility.Public || !await IsPublicActorAsync(video.AuthorId, token))
        {
            return;
        }

        // The concurrency token prevents a simultaneous publication from staging the same fan-out twice.
        video.PublicationNotificationAt = now;
        var subscribers = db.ChannelSubscriptions.Where(item => item.ChannelId == video.ChannelId).Select(item => item.UserId);
        var recipients = await Recipients().Where(user => user.Id != video.AuthorId && subscribers.Contains(user.Id))
            .Select(ProjectRecipient).ToListAsync(token);
        foreach (var recipient in recipients)
        {
            Stage(recipient, UserNotificationKind.NewVideo, video.Id, now, video.AuthorId, video.Id);
        }
    }

    internal async Task CommentPostedAsync(Comment comment, CancellationToken token)
    {
        if (!await IsPublicActorAsync(comment.AuthorId, token))
        {
            return;
        }

        var usernames = MentionPattern().Matches(comment.Text)
            .Select(match => match.Groups[1].Value.ToLowerInvariant())
            .Where(name => name.Length is >= 3 and <= 30)
            .Distinct().ToArray();
        var parentAuthorId = comment.ParentCommentId is { } parentId
            ? await db.Comments.Where(item => item.Id == parentId && !item.IsDeleted)
                .Select(item => (Guid?)item.AuthorId).FirstOrDefaultAsync(token)
            : null;
        if (usernames.Length == 0 && parentAuthorId == null)
        {
            return;
        }

        var accessibleRecipient = db.Videos.Where(video => video.Id == comment.VideoId);
        var recipients = await Recipients()
            .Where(user => user.Id != comment.AuthorId &&
                (user.Id == parentAuthorId || usernames.Contains(user.Username.ToLower())) &&
                accessibleRecipient.Any(video => video.AuthorId == user.Id ||
                    (video.Status == VideoStatus.Ready &&
                     (video.Visibility == VideoVisibility.Public || video.Visibility == VideoVisibility.Unlisted) &&
                     video.Author != null && (video.Author.PrivacySettings == null || video.Author.PrivacySettings.IsProfilePublic))))
            .Select(ProjectRecipient).ToListAsync(token);
        foreach (var recipient in recipients)
        {
            var isReply = recipient.Id == parentAuthorId;
            var settings = recipient.Settings ?? new();
            if (isReply && settings.CommentReplies)
            {
                Stage(recipient, UserNotificationKind.CommentReply, comment.Id, comment.CreatedAt,
                    comment.AuthorId, comment.VideoId, comment.Id);
            }
            else if (usernames.Contains(recipient.Username.ToLowerInvariant()))
            {
                Stage(recipient, UserNotificationKind.Mention, comment.Id, comment.CreatedAt,
                    comment.AuthorId, comment.VideoId, comment.Id);
            }
        }
    }

    internal async Task SubscriberAddedAsync(ChannelSubscription subscription, Guid ownerId, CancellationToken token)
    {
        if (!await IsPublicActorAsync(subscription.UserId, token))
        {
            return;
        }

        var recipient = await Recipients().Where(user => user.Id == ownerId).Select(ProjectRecipient).SingleOrDefaultAsync(token);
        if (recipient != null)
        {
            Stage(recipient, UserNotificationKind.NewSubscriber, subscription.Id, subscription.CreatedAt,
                subscription.UserId, channelId: subscription.ChannelId);
        }
    }

    internal async Task SystemAsync(Guid recipientId, UserNotificationKind kind, Guid eventId, DateTime now, CancellationToken token)
    {
        var recipient = await Recipients().Where(user => user.Id == recipientId)
            .Select(ProjectRecipient).SingleOrDefaultAsync(token);
        if (recipient != null)
        {
            Stage(recipient, kind, eventId, now);
        }
    }

    private IQueryable<User> Recipients() => db.User.AsNoTracking().Where(user =>
        user.Status == UserStatus.Active &&
        (user.NotificationSettings == null || user.NotificationSettings.InAppNotifications || user.NotificationSettings.EmailNotifications));

    private Task<bool> IsPublicActorAsync(Guid id, CancellationToken token) =>
        db.User.AsNoTracking().AnyAsync(user => user.Id == id && user.Status == UserStatus.Active &&
            (user.PrivacySettings == null || user.PrivacySettings.IsProfilePublic), token);

    private static readonly System.Linq.Expressions.Expression<Func<User, Recipient>> ProjectRecipient =
        user => new Recipient(user.Id, user.Username, user.Email != null && user.IsEmailVerified, user.NotificationSettings);

    private void Stage(Recipient recipient, UserNotificationKind kind, Guid eventId, DateTime now,
        Guid? actorId = null, Guid? videoId = null, Guid? commentId = null, Guid? channelId = null)
    {
        var settings = recipient.Settings ?? new();
        var email = settings.EmailNotifications && recipient.HasVerifiedEmail;
        if ((!settings.InAppNotifications && !email) || !NotificationPolicy.Allows(settings, kind))
        {
            return;
        }

        db.UserNotifications.Add(new UserNotification
        {
            Id = Guid.NewGuid(), RecipientId = recipient.Id, Kind = kind, EventId = eventId,
            CreatedAt = now, ActorId = actorId, VideoId = videoId, CommentId = commentId,
            ChannelId = channelId, InApp = settings.InAppNotifications, EmailDueAt = email ? now : null
        });
    }

    private sealed record Recipient(Guid Id, string Username, bool HasVerifiedEmail, UserNotificationSettings? Settings);

    [GeneratedRegex(@"(?<![\p{L}\p{N}_.+\-])@([\p{L}\p{N}_-]+(?:\.[\p{L}\p{N}_-]+)*)", RegexOptions.CultureInvariant)]
    private static partial Regex MentionPattern();
}
