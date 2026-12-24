using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public sealed class VideoStatsCollectionConfiguration : IEntityTypeConfiguration<VideoStatsCollection>
{
    public void Configure(EntityTypeBuilder<VideoStatsCollection> builder)
    {
        builder.ToTable("VideoStatsCollection", table =>
            table.HasCheckConstraint("CK_VideoStatsCollection_Singleton", "\"Id\" = 1"));
        builder.HasKey(collection => collection.Id);
        builder.Property(collection => collection.Id).ValueGeneratedNever();
        builder.Property(collection => collection.TotalViewsStartedAt).IsRequired();
    }
}
