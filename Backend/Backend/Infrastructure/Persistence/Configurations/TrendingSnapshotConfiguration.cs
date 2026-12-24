using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

internal sealed class TrendingSnapshotConfiguration : IEntityTypeConfiguration<TrendingSnapshot>
{
    public void Configure(EntityTypeBuilder<TrendingSnapshot> builder)
    {
        builder.HasKey(snapshot => snapshot.Id);
        builder.HasIndex(snapshot => snapshot.AsOfUtc).IsUnique();
    }
}

internal sealed class TrendingEntryConfiguration : IEntityTypeConfiguration<TrendingEntry>
{
    public void Configure(EntityTypeBuilder<TrendingEntry> builder)
    {
        // The entity ID is polymorphic. Live queries join by type and check public access.
        builder.HasKey(entry => new { entry.SnapshotId, entry.PeriodHours, entry.Type, entry.Position });
        builder.HasOne<TrendingSnapshot>()
            .WithMany()
            .HasForeignKey(entry => entry.SnapshotId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
