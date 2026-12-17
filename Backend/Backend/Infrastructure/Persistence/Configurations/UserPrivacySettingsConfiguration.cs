using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class UserPrivacySettingsConfiguration : IEntityTypeConfiguration<UserPrivacySettings>
{
    public void Configure(EntityTypeBuilder<UserPrivacySettings> builder)
    {
        builder.ToTable("UserPrivacySettings");

        builder.HasKey(settings => settings.UserId);

        builder.Property(settings => settings.IsProfilePublic)
            .HasDefaultValue(UserPrivacySettings.DefaultIsProfilePublic);
        builder.Property(settings => settings.IsSubscriptionsPublic)
            .HasDefaultValue(UserPrivacySettings.DefaultIsSubscriptionsPublic);
        builder.Property(settings => settings.IsLikedVideosPublic)
            .HasDefaultValue(UserPrivacySettings.DefaultIsLikedVideosPublic);
        builder.Property(settings => settings.IsWatchHistoryPublic)
            .HasDefaultValue(UserPrivacySettings.DefaultIsWatchHistoryPublic);
        builder.Property(settings => settings.IsDiscoverable)
            .HasDefaultValue(UserPrivacySettings.DefaultIsDiscoverable);

        builder.HasOne(settings => settings.User)
            .WithOne(user => user.PrivacySettings)
            .HasForeignKey<UserPrivacySettings>(settings => settings.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
