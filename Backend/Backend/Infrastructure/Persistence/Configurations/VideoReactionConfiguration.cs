using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class VideoReactionConfiguration : IEntityTypeConfiguration<VideoReaction>
{
    public void Configure(EntityTypeBuilder<VideoReaction> builder)
    {
        builder.ToTable("VideoReactions");

        builder.HasKey(reaction => reaction.Id);

        builder.Property(reaction => reaction.CreatedAt)
            .IsRequired();

        builder.HasOne(reaction => reaction.User)
            .WithMany()
            .HasForeignKey(reaction => reaction.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(reaction => reaction.Video)
            .WithMany(video => video.Reactions)
            .HasForeignKey(reaction => reaction.VideoId)
            .OnDelete(DeleteBehavior.Cascade);

        // Один пользователь может оставить только одну реакцию на видео.
        builder.HasIndex(reaction => new { reaction.UserId, reaction.VideoId })
            .IsUnique();

        builder.HasIndex(reaction => reaction.VideoId);
    }
}
