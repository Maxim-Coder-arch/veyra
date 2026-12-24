using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class VideoConfiguration : IEntityTypeConfiguration<Video>
{
    public void Configure(EntityTypeBuilder<Video> builder)
    {
        builder.ToTable("Videos", table =>
        {
            table.HasCheckConstraint(
                "CK_Videos_DurationSeconds",
                "\"DurationSeconds\" IS NULL OR \"DurationSeconds\" >= 0");
            table.HasCheckConstraint(
                "CK_Videos_FileSizeBytes",
                "\"FileSizeBytes\" IS NULL OR \"FileSizeBytes\" >= 0");
            table.HasCheckConstraint(
                "CK_Videos_Dimensions",
                "(\"Width\" IS NULL OR \"Width\" > 0) AND (\"Height\" IS NULL OR \"Height\" > 0)");
            table.HasCheckConstraint(
                "CK_Videos_ViewsCount",
                "\"ViewsCount\" >= 0");
        });

        builder.HasKey(video => video.Id);

        builder.Property(video => video.Title)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(video => video.Description)
            .IsRequired()
            .HasMaxLength(5000);

        builder.Property(video => video.VideoUrl)
            .IsRequired()
            .HasMaxLength(2000);

        builder.Property(video => video.ThumbnaiUrl)
            .HasMaxLength(2000);

        builder.Property(video => video.ContentType)
            .HasConversion<int>()
            .HasDefaultValue(VideoContentType.Video);

        builder.Property(video => video.Status)
            .HasConversion<int>()
            .HasDefaultValue(VideoStatus.Ready);

        builder.Property(video => video.Visibility)
            .HasConversion<int>()
            .HasDefaultValue(VideoVisibility.Private)
            .ValueGeneratedNever();

        builder.Property(video => video.OriginalFileKey)
            .HasMaxLength(512);

        builder.Property(video => video.CustomThumbnailKey)
            .HasMaxLength(512)
            .IsConcurrencyToken();

        builder.Property(video => video.GeneratedThumbnailKey)
            .HasMaxLength(512);

        // Вычисляемый ключ обложки не хранится в БД.
        builder.Ignore(video => video.ThumbnailKey);

        builder.Property(video => video.CreatedAt)
            .IsRequired();

        builder.HasOne(video => video.Category)
            .WithMany(category => category.Videos)
            .HasForeignKey(video => video.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(video => video.Author)
            .WithMany()
            .HasForeignKey(video => video.AuthorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(video => video.Channel)
            .WithMany(channel => channel.Videos)
            .HasForeignKey(video => video.ChannelId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(video => video.AuthorId);
        builder.HasIndex(video => video.ChannelId);
        builder.HasIndex(video => video.CategoryId);
        builder.HasIndex(video => new { video.Status, video.Visibility });
        builder.HasIndex(video => video.PublishedAt);
        builder.Property(video => video.PublicationNotificationAt).IsConcurrencyToken();
    }
}
