using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public sealed class SearchQueryStatisticConfiguration : IEntityTypeConfiguration<SearchQueryStatistic>
{
    public void Configure(EntityTypeBuilder<SearchQueryStatistic> builder)
    {
        builder.ToTable("SearchQueryStatistics");
        builder.HasKey(row => row.QueryKey);
        builder.Property(row => row.QueryKey).HasMaxLength(64);
        builder.HasIndex(row => new { row.Bucket, row.LastUsedAt });
        builder.HasIndex(row => row.LastUsedAt);
    }
}
