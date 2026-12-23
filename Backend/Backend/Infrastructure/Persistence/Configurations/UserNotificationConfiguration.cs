using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

internal sealed class UserNotificationConfiguration : IEntityTypeConfiguration<UserNotification>
{
    public void Configure(EntityTypeBuilder<UserNotification> builder)
    {
        builder.HasKey(item => item.Id);
        builder.HasIndex(item => new { item.RecipientId, item.Kind, item.EventId }).IsUnique();
        builder.HasIndex(item => new { item.RecipientId, item.CreatedAt, item.Id })
            .HasFilter("\"InApp\" AND \"DeletedAt\" IS NULL");
        builder.HasIndex(item => item.RecipientId, "IX_UserNotifications_Unread")
            .HasFilter("\"InApp\" AND \"DeletedAt\" IS NULL AND \"ReadAt\" IS NULL");
        builder.HasIndex(item => item.EmailDueAt).HasFilter("\"EmailDueAt\" IS NOT NULL");
        builder.HasOne(item => item.Recipient).WithMany().HasForeignKey(item => item.RecipientId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(item => item.Actor).WithMany().HasForeignKey(item => item.ActorId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(item => item.Video).WithMany().HasForeignKey(item => item.VideoId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(item => item.Comment).WithMany().HasForeignKey(item => item.CommentId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(item => item.Channel).WithMany().HasForeignKey(item => item.ChannelId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
