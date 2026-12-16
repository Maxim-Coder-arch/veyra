using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class UserAvatarConfiguration : IEntityTypeConfiguration<UserAvatar>
{
    public void Configure(EntityTypeBuilder<UserAvatar> builder)
    {
        builder.ToTable("UserAvatars");

        builder.HasKey(avatar => avatar.UserId);

        builder.Property(avatar => avatar.Content)
            .IsRequired()
            .HasColumnType("bytea");

        builder.Property(avatar => avatar.ContentType)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(avatar => avatar.UpdatedAt)
            .IsRequired();

        builder.HasOne(avatar => avatar.User)
            .WithOne(user => user.Avatar)
            .HasForeignKey<UserAvatar>(avatar => avatar.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
