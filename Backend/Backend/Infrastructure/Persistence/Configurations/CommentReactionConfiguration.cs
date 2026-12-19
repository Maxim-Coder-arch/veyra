using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class CommentReactionConfiguration : IEntityTypeConfiguration<CommentReaction>
{
    public void Configure(EntityTypeBuilder<CommentReaction> builder)
    {
        builder.ToTable("CommentReactions");

        builder.HasKey(reaction => reaction.Id);

        builder.Property(reaction => reaction.CreatedAt)
            .IsRequired();

        builder.HasOne(reaction => reaction.User)
            .WithMany()
            .HasForeignKey(reaction => reaction.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(reaction => reaction.Comment)
            .WithMany(comment => comment.Reactions)
            .HasForeignKey(reaction => reaction.CommentId)
            .OnDelete(DeleteBehavior.Cascade);

        // Один пользователь может иметь только одну актуальную реакцию на комментарий.
        builder.HasIndex(reaction => new { reaction.UserId, reaction.CommentId })
            .IsUnique();

        builder.HasIndex(reaction => reaction.CommentId);
    }
}
