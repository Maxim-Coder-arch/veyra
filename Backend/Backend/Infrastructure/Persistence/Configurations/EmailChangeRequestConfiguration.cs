using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class EmailChangeRequestConfiguration : IEntityTypeConfiguration<EmailChangeRequest>
{
    public void Configure(EntityTypeBuilder<EmailChangeRequest> builder)
    {
        builder.ToTable("EmailChangeRequests");

        builder.HasKey(request => request.Id);

        builder.Property(request => request.NewEmail)
            .IsRequired()
            .HasMaxLength(320);

        builder.Property(request => request.TokenHash)
            .IsRequired()
            .HasMaxLength(128);

        builder.HasIndex(request => request.TokenHash)
            .IsUnique();

        builder.HasIndex(request => request.UserId);

        builder.Property(request => request.CreatedAt).IsRequired();
        builder.Property(request => request.ExpiresAt).IsRequired();
        builder.Property(request => request.UsedAt).IsConcurrencyToken();

        builder.HasOne(request => request.User)
            .WithMany(user => user.EmailChangeRequests)
            .HasForeignKey(request => request.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
