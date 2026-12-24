using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class ChannelSubscriptionConfiguration : IEntityTypeConfiguration<ChannelSubscription>
{
    public void Configure(EntityTypeBuilder<ChannelSubscription> builder)
    {
        builder.ToTable("ChannelSubscriptions");

        builder.HasKey(subscription => subscription.Id);

        builder.Property(subscription => subscription.CreatedAt)
            .IsRequired();

        builder.HasOne(subscription => subscription.User)
            .WithMany()
            .HasForeignKey(subscription => subscription.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(subscription => subscription.Channel)
            .WithMany(channel => channel.Subscriptions)
            .HasForeignKey(subscription => subscription.ChannelId)
            .OnDelete(DeleteBehavior.Cascade);

        // Один пользователь может быть подписан на канал только один раз.
        builder.HasIndex(subscription => new { subscription.UserId, subscription.ChannelId })
            .IsUnique();

        builder.HasIndex(subscription => subscription.ChannelId);
    }
}
