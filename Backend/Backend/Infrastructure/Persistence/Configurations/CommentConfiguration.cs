using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class CommentConfiguration : IEntityTypeConfiguration<Comment>
{
    public void Configure(EntityTypeBuilder<Comment> builder)
    {
        builder.ToTable("Comments", table =>
            table.HasCheckConstraint(
                "CK_Comments_Depth",
                $"\"Depth\" >= 0 AND \"Depth\" <= {Comment.MaxDepth}"));

        builder.HasKey(comment => comment.Id);

        builder.Property(comment => comment.Text)
            .IsRequired();

        builder.Property(comment => comment.Depth)
            .HasDefaultValue(0);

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

        // Самоссылочная связь для ответов: удаление родителя удаляет ветку ответов.
        builder.HasOne(comment => comment.ParentComment)
            .WithMany(parent => parent.Replies)
            .HasForeignKey(comment => comment.ParentCommentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(comment => comment.AuthorId);
        builder.HasIndex(comment => comment.VideoId);
        builder.HasIndex(comment => comment.ParentCommentId);
        builder.HasIndex(comment => new { comment.VideoId, comment.ParentCommentId });
    }
}
