using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class VideoViewConfiguration : IEntityTypeConfiguration<VideoView>
{
    public void Configure(EntityTypeBuilder<VideoView> builder)
    {
        builder.ToTable("VideoViews", table =>
        {
            table.HasCheckConstraint("CK_VideoViews_AnonymousIdentity",
                "\"UserId\" IS NULL OR \"AnonymousViewerId\" IS NULL");
            table.HasCheckConstraint(
                "CK_VideoViews_WatchedSeconds",
                "\"WatchedSeconds\" >= 0");
        });

        builder.HasKey(view => view.Id);

        builder.Property(view => view.ViewedAt)
            .IsRequired();

        builder.Property(view => view.IsQualified)
            .HasDefaultValue(false);

        builder.Property(view => view.Source)
            .HasConversion<int>()
            .HasDefaultValue(VideoViewSource.Unknown);

        builder.Property(view => view.IpAddress)
            .HasMaxLength(64);

        builder.Property(view => view.UserAgent)
            .HasMaxLength(512);

        builder.HasOne(view => view.Video)
            .WithMany(video => video.Views)
            .HasForeignKey(view => view.VideoId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(view => view.User)
            .WithMany()
            .HasForeignKey(view => view.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(view => view.SessionId)
            .IsUnique()
            .HasFilter("\"SessionId\" IS NOT NULL")
            .HasDatabaseName("UX_VideoViews_SessionId");
        builder.HasIndex(view => view.ViewedAt);
        builder.HasIndex(view => new { view.VideoId, view.AnonymousViewerId, view.ViewedAt })
            .HasFilter("\"AnonymousViewerId\" IS NOT NULL")
            .HasDatabaseName("IX_VideoViews_AnonymousViewer");
        builder.HasIndex(view => new { view.UserId, view.ViewedAt });
        builder.HasIndex(view => new { view.VideoId, view.ViewedAt });
        builder.HasIndex(view => new { view.VideoId, view.QualifiedAt });
        builder.HasIndex(view => view.QualifiedAt)
            .HasFilter("\"IsQualified\" AND \"QualifiedAt\" IS NOT NULL")
            .HasDatabaseName("IX_VideoViews_TrendingQualifiedAt");
    }
}
