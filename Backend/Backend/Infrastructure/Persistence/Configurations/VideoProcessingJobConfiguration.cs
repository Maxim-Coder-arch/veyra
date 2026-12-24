using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class VideoProcessingJobConfiguration : IEntityTypeConfiguration<VideoProcessingJob>
{
    public void Configure(EntityTypeBuilder<VideoProcessingJob> builder)
    {
        builder.ToTable("VideoProcessingJobs", table =>
        {
            table.HasCheckConstraint(
                "CK_VideoProcessingJobs_Status",
                $"\"Status\" >= {(int)VideoProcessingStatus.Pending} AND \"Status\" <= {(int)VideoProcessingStatus.Failed}");
            table.HasCheckConstraint(
                "CK_VideoProcessingJobs_Attempts",
                "\"Attempts\" >= 0");
        });

        builder.HasKey(job => job.Id);

        builder.Property(job => job.Status)
            .HasConversion<int>()
            .HasDefaultValue(VideoProcessingStatus.Pending)
            .IsConcurrencyToken();

        // Время захвата — токен владения заданием: если задание успел перехватить другой воркер,
        // сохранение результата старым воркером завершится ошибкой конкурентности.
        builder.Property(job => job.LockedAt)
            .IsConcurrencyToken();

        builder.Property(job => job.ErrorMessage)
            .HasMaxLength(2000);

        builder.Property(job => job.CreatedAt)
            .IsRequired();

        builder.HasOne(job => job.Video)
            .WithMany()
            .HasForeignKey(job => job.VideoId)
            .OnDelete(DeleteBehavior.Cascade);

        // Для одного видео допускается только одно задание обработки: повторный запуск
        // переиспользует существующую запись, а не создаёт дубликат.
        builder.HasIndex(job => job.VideoId)
            .IsUnique()
            .HasDatabaseName("UX_VideoProcessingJobs_VideoId");

        builder.HasIndex(job => new { job.Status, job.CreatedAt });
    }
}
