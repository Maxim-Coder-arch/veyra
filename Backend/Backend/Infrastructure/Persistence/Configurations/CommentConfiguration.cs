using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class CommentConfiguration : IEntityTypeConfiguration<Comment>
{
    public void Configure(EntityTypeBuilder<Comment> builder)
    {
        // Вложенность не ограничена: ограничение CK_Comments_Depth удалено.
        builder.ToTable("Comments");

        builder.HasKey(comment => comment.Id);

        builder.Property(comment => comment.Text)
            .IsRequired();

        builder.Property(comment => comment.Depth)
            .HasDefaultValue(0);

        builder.Property(comment => comment.IsDeleted)
            .HasDefaultValue(false)
            .ValueGeneratedNever()
            .IsConcurrencyToken();

        builder.Property(comment => comment.UpdatedAt)
            .IsConcurrencyToken();

        builder.Property(comment => comment.CreatedAt)
            .IsRequired();

        builder.HasOne(comment => comment.Author)
            .WithMany()
            .HasForeignKey(comment => comment.AuthorId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(comment => comment.Video)
            .WithMany(video => video.Comments)
            .HasForeignKey(comment => comment.VideoId)
            .OnDelete(DeleteBehavior.Cascade);

        // Самоссылочная связь: удаление родителя не должно удалять ветку ответов.
        // Мягкое удаление выполняется в CommentHelper, а физическое удаление
        // (видео/аккаунт) удаляет комментарии явно — от самых глубоких к корню.
        builder.HasOne(comment => comment.ParentComment)
            .WithMany(parent => parent.Replies)
            .HasForeignKey(comment => comment.ParentCommentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(comment => comment.AuthorId);
        builder.HasIndex(comment => comment.CreatedAt)
            .HasFilter("NOT \"IsDeleted\"")
            .HasDatabaseName("IX_Comments_TrendingCreatedAt");
        builder.HasIndex(comment => comment.VideoId);
        builder.HasIndex(comment => comment.ParentCommentId);
        builder.HasIndex(comment => new { comment.VideoId, comment.ParentCommentId });
        builder.HasIndex(comment => new { comment.VideoId, comment.ParentCommentId, comment.CreatedAt, comment.Id });
    }
}
