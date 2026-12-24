using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class VideoUploadSessionConfiguration : IEntityTypeConfiguration<VideoUploadSession>
{
    // Максимальный размер исходного видео — 10 GiB.
    private const long MaxFileSizeBytes = 10L * 1024 * 1024 * 1024;

    public void Configure(EntityTypeBuilder<VideoUploadSession> builder)
    {
        builder.ToTable("VideoUploadSessions", table =>
        {
            table.HasCheckConstraint(
                "CK_VideoUploadSessions_FileSize",
                $"\"FileSize\" > 0 AND \"FileSize\" <= {MaxFileSizeBytes}");
            table.HasCheckConstraint(
                "CK_VideoUploadSessions_PartSize",
                "\"PartSize\" > 0");
            table.HasCheckConstraint(
                "CK_VideoUploadSessions_TotalParts",
                "\"TotalParts\" > 0");
            table.HasCheckConstraint(
                "CK_VideoUploadSessions_Status",
                $"\"Status\" >= {(int)VideoUploadStatus.Initiated} AND \"Status\" <= {(int)VideoUploadStatus.Failed}");
        });

        builder.HasKey(session => session.Id);

        builder.Property(session => session.StorageUploadId)
            .IsRequired()
            .HasMaxLength(1024);

        builder.Property(session => session.StorageKey)
            .IsRequired()
            .HasMaxLength(512);

        builder.Property(session => session.FileName)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(session => session.ContentType)
            .IsRequired()
            .HasMaxLength(100);

        // Статус — токен конкурентности: переходы состояний выполняются условным UPDATE
        // (WHERE Status = исходный), поэтому параллельные Complete/Cancel/Expire не перезаписывают друг друга.
        builder.Property(session => session.Status)
            .HasConversion<int>()
            .HasDefaultValue(VideoUploadStatus.Initiated)
            .IsConcurrencyToken();

        builder.Property(session => session.CreatedAt)
            .IsRequired();

        builder.Property(session => session.ExpiresAt)
            .IsRequired();

        builder.HasOne(session => session.Video)
            .WithMany()
            .HasForeignKey(session => session.VideoId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(session => session.User)
            .WithMany()
            .HasForeignKey(session => session.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(session => session.VideoId)
            .HasDatabaseName("IX_VideoUploadSessions_VideoId");
        builder.HasIndex(session => session.UserId);
        builder.HasIndex(session => session.Status);

        // У черновика видео может быть только одна активная сессия загрузки.
        builder.HasIndex(session => session.VideoId)
            .IsUnique()
            .HasFilter(
                $"\"Status\" IN ({(int)VideoUploadStatus.Initiated}, {(int)VideoUploadStatus.Uploading}, {(int)VideoUploadStatus.Completing})")
            .HasDatabaseName("UX_VideoUploadSessions_ActiveVideo");
    }
}
