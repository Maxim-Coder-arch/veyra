using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class FeedImpressionConfiguration : IEntityTypeConfiguration<FeedImpression>
{
    public void Configure(EntityTypeBuilder<FeedImpression> builder)
    {
        builder.ToTable("FeedImpressions", table =>
            table.HasCheckConstraint(
                "CK_FeedImpressions_Position",
                "\"Position\" >= 0"));

        builder.HasKey(impression => impression.Id);

        builder.Property(impression => impression.Source)
            .HasConversion<int>()
            .HasDefaultValue(VideoViewSource.Unknown);

        builder.Property(impression => impression.CreatedAt)
            .IsRequired();

        builder.HasOne(impression => impression.FeedSession)
            .WithMany()
            .HasForeignKey(impression => impression.FeedSessionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(impression => impression.Video)
            .WithMany()
            .HasForeignKey(impression => impression.VideoId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(impression => impression.User)
            .WithMany()
            .HasForeignKey(impression => impression.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(impression => new { impression.FeedSessionId, impression.VideoId }).IsUnique();
        builder.HasIndex(impression => new { impression.VideoId, impression.CreatedAt });
        builder.HasIndex(impression => new { impression.UserId, impression.CreatedAt });
    }
}
