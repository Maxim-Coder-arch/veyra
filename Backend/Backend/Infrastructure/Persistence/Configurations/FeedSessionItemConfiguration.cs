using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class FeedSessionItemConfiguration : IEntityTypeConfiguration<FeedSessionItem>
{
    public void Configure(EntityTypeBuilder<FeedSessionItem> builder)
    {
        builder.ToTable("FeedSessionItems", table =>
            table.HasCheckConstraint(
                "CK_FeedSessionItems_Position",
                "\"Position\" >= 0"));

        builder.HasKey(item => item.Id);

        builder.HasOne(item => item.FeedSession)
            .WithMany(session => session.Items)
            .HasForeignKey(item => item.FeedSessionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(item => item.Video)
            .WithMany()
            .HasForeignKey(item => item.VideoId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(item => new { item.FeedSessionId, item.VideoId }).IsUnique();
        builder.HasIndex(item => new { item.FeedSessionId, item.Position }).IsUnique();
    }
}
