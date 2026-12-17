using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class ChannelImageConfiguration : IEntityTypeConfiguration<ChannelImage>
{
    public void Configure(EntityTypeBuilder<ChannelImage> builder)
    {
        builder.ToTable("ChannelImages");

        builder.HasKey(image => new { image.ChannelId, image.Kind });

        builder.Property(image => image.Kind)
            .HasConversion<int>();

        builder.Property(image => image.Content)
            .IsRequired()
            .HasColumnType("bytea");

        builder.Property(image => image.ContentType)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(image => image.UpdatedAt)
            .IsRequired();

        builder.HasOne(image => image.Channel)
            .WithMany(channel => channel.Images)
            .HasForeignKey(image => image.ChannelId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
