using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class UserPreferencesConfiguration : IEntityTypeConfiguration<UserPreferences>
{
    public void Configure(EntityTypeBuilder<UserPreferences> builder)
    {
        builder.ToTable("UserPreferences");

        builder.HasKey(preferences => preferences.UserId);

        builder.Property(preferences => preferences.Theme)
            .IsRequired()
            .HasMaxLength(32)
            .HasDefaultValue(UserPreferences.DefaultThemeName);

        builder.Property(preferences => preferences.Language)
            .IsRequired()
            .HasMaxLength(16)
            .HasDefaultValue(UserPreferences.DefaultLanguageCode);

        builder.Property(preferences => preferences.ReduceMotion)
            .HasDefaultValue(UserPreferences.DefaultReduceMotionValue);

        builder.Property(preferences => preferences.AutoplayNextVideo)
            .HasDefaultValue(UserPreferences.DefaultAutoplayNextValue);

        builder.Property(preferences => preferences.AutoplayPreviews)
            .HasDefaultValue(UserPreferences.DefaultAutoplayPreviewsValue);

        builder.Property(preferences => preferences.DefaultVideoQuality)
            .IsRequired()
            .HasMaxLength(16)
            .HasDefaultValue(UserPreferences.DefaultQualityValue);

        builder.Property(preferences => preferences.DefaultSubtitlesEnabled)
            .HasDefaultValue(UserPreferences.DefaultSubtitlesValue);

        builder.Property(preferences => preferences.PreviewSoundEnabled)
            .HasDefaultValue(UserPreferences.DefaultPreviewSoundValue);

        builder.HasOne(preferences => preferences.User)
            .WithOne(user => user.Preferences)
            .HasForeignKey<UserPreferences>(preferences => preferences.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
