using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class FeedSessionConfiguration : IEntityTypeConfiguration<FeedSession>
{
    public void Configure(EntityTypeBuilder<FeedSession> builder)
    {
        builder.ToTable("FeedSessions");

        builder.HasKey(session => session.Id);

        builder.Property(session => session.Source)
            .HasConversion<int>();

        builder.Property(session => session.CreatedAt)
            .IsRequired();

        builder.Property(session => session.ExpiresAt)
            .IsRequired();

        builder.HasOne(session => session.User)
            .WithMany()
            .HasForeignKey(session => session.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(session => session.UserId);
        builder.HasIndex(session => session.ExpiresAt);
    }
}
