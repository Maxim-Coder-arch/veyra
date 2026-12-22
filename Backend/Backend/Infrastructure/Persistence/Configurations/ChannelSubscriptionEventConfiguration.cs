using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public sealed class ChannelSubscriptionEventConfiguration : IEntityTypeConfiguration<ChannelSubscriptionEvent>
{
    public void Configure(EntityTypeBuilder<ChannelSubscriptionEvent> builder)
    {
        builder.ToTable("ChannelSubscriptionEvents");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.EventType).HasConversion<int>();
        builder.Property(item => item.CreatedAt).IsRequired();

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(item => item.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne<Channel>()
            .WithMany()
            .HasForeignKey(item => item.ChannelId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(item => new { item.ChannelId, item.CreatedAt });
    }
}
