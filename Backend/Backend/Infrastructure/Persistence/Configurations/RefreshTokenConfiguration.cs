using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("RefreshTokens");

        builder.HasKey(token => token.Id);

        builder.Property(token => token.TokenHash)
            .IsRequired()
            .HasMaxLength(128);

        builder.HasIndex(token => token.TokenHash)
            .IsUnique();

        builder.Property(token => token.CreatedAt).IsRequired();
        builder.Property(token => token.ExpiresAt).IsRequired();

        builder.Property(token => token.UserAgent)
            .HasMaxLength(512);

        builder.Property(token => token.IpAddress)
            .HasMaxLength(64);

        builder.HasIndex(token => token.UserId);

        // Токен конкурентности: отзыв/ротация выполняются как UPDATE ... WHERE RevokedAt IS NULL,
        // поэтому один refresh-токен нельзя использовать дважды параллельными запросами.
        builder.Property(token => token.RevokedAt).IsConcurrencyToken();

        builder.HasOne(token => token.User)
            .WithMany(user => user.RefreshTokens)
            .HasForeignKey(token => token.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
