using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class VideoPlaybackSessionConfiguration : IEntityTypeConfiguration<VideoPlaybackSession>
{
    public void Configure(EntityTypeBuilder<VideoPlaybackSession> builder)
    {
        builder.ToTable("VideoPlaybackSessions", table =>
            table.HasCheckConstraint("CK_VideoPlaybackSessions_AnonymousIdentity",
                "\"UserId\" IS NULL OR \"AnonymousViewerId\" IS NULL"));

        builder.HasKey(session => session.Id);

        builder.Property(session => session.Source)
            .HasConversion<int>();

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

        builder.HasIndex(session => session.VideoId);
        builder.HasIndex(session => session.UserId);
        builder.HasIndex(session => session.ExpiresAt);
    }
}
