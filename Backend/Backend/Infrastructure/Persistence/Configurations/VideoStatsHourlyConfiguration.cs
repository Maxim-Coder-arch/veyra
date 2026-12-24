using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class VideoStatsHourlyConfiguration : IEntityTypeConfiguration<VideoStatsHourly>
{
    public void Configure(EntityTypeBuilder<VideoStatsHourly> builder)
    {
        builder.ToTable("VideoStatsHourly", table =>
        {
            table.HasCheckConstraint("CK_VideoStatsHourly_TotalViewsCount", "\"TotalViewsCount\" >= 0");
            table.HasCheckConstraint(
                "CK_VideoStatsHourly_ViewsCount",
                "\"ViewsCount\" >= 0 AND \"CompletedViewsCount\" >= 0 AND \"CompletedViewsCount\" <= \"ViewsCount\"");
            table.HasCheckConstraint(
                "CK_VideoStatsHourly_WatchSecondsTotal",
                "\"WatchSecondsTotal\" >= 0");
            table.HasCheckConstraint(
                "CK_VideoStatsHourly_ImpressionsCount",
                "\"ImpressionsCount\" >= 0");
        });

        builder.HasKey(stats => new { stats.VideoId, stats.HourStart });

        builder.Property(stats => stats.TotalViewsCount).HasDefaultValue(0);

        builder.Property(stats => stats.HourStart)
            .IsRequired();

        builder.Property(stats => stats.UpdatedAt)
            .IsRequired();

        builder.HasOne(stats => stats.Video)
            .WithMany()
            .HasForeignKey(stats => stats.VideoId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(stats => stats.HourStart);
    }
}
