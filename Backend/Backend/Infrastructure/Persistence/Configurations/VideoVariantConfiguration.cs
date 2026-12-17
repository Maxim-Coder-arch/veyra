using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class VideoVariantConfiguration : IEntityTypeConfiguration<VideoVariant>
{
    public void Configure(EntityTypeBuilder<VideoVariant> builder)
    {
        builder.ToTable("VideoVariants", table =>
        {
            table.HasCheckConstraint(
                "CK_VideoVariants_Dimensions",
                "\"Width\" > 0 AND \"Height\" > 0");
            table.HasCheckConstraint(
                "CK_VideoVariants_BitrateKbps",
                "\"BitrateKbps\" >= 0");
            table.HasCheckConstraint(
                "CK_VideoVariants_FileSizeBytes",
                "\"FileSizeBytes\" >= 0");
        });

        builder.HasKey(variant => variant.Id);

        builder.Property(variant => variant.Format)
            .HasConversion<int>()
            .HasDefaultValue(VideoVariantFormat.Mp4);

        builder.Property(variant => variant.Codec)
            .HasMaxLength(32);

        builder.Property(variant => variant.FileKey)
            .IsRequired()
            .HasMaxLength(512);

        builder.Property(variant => variant.CreatedAt)
            .IsRequired();

        builder.HasOne(variant => variant.Video)
            .WithMany(video => video.Variants)
            .HasForeignKey(variant => variant.VideoId)
            .OnDelete(DeleteBehavior.Cascade);

        // Один вариант на формат и разрешение в рамках видео.
        builder.HasIndex(variant => new { variant.VideoId, variant.Format, variant.Width, variant.Height })
            .IsUnique();
    }
}
