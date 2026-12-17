using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class UserNotificationSettingsConfiguration : IEntityTypeConfiguration<UserNotificationSettings>
{
    public void Configure(EntityTypeBuilder<UserNotificationSettings> builder)
    {
        builder.ToTable("UserNotificationSettings");

        builder.HasKey(settings => settings.UserId);

        builder.Property(settings => settings.NewVideosFromSubscriptions)
            .HasDefaultValue(UserNotificationSettings.DefaultNewVideosFromSubscriptions);
        builder.Property(settings => settings.CommentReplies)
            .HasDefaultValue(UserNotificationSettings.DefaultCommentReplies);
        builder.Property(settings => settings.Mentions)
            .HasDefaultValue(UserNotificationSettings.DefaultMentions);
        builder.Property(settings => settings.NewSubscribers)
            .HasDefaultValue(UserNotificationSettings.DefaultNewSubscribers);
        builder.Property(settings => settings.LiveStreamStarted)
            .HasDefaultValue(UserNotificationSettings.DefaultLiveStreamStarted);
        builder.Property(settings => settings.SystemNotifications)
            .HasDefaultValue(UserNotificationSettings.DefaultSystemNotifications);
        builder.Property(settings => settings.InAppNotifications)
            .HasDefaultValue(UserNotificationSettings.DefaultInAppNotifications);
        builder.Property(settings => settings.EmailNotifications)
            .HasDefaultValue(UserNotificationSettings.DefaultEmailNotifications);

        builder.HasOne(settings => settings.User)
            .WithOne(user => user.NotificationSettings)
            .HasForeignKey<UserNotificationSettings>(settings => settings.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
