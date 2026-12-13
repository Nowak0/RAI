using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TransitRadar.Domain.Entities;
using TransitRadar.Domain.ValueObjects;

namespace TransitRadar.Infrastructure.Persistence.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");
        builder.HasKey(u => u.Id);

        builder.Property(u => u.UserName)
            .HasColumnName("UserName")
            .HasConversion(vo => vo.Value, raw => new UserName(raw))
            .HasMaxLength(UserName.MaxLength)
            .IsRequired();

        builder.HasIndex(u => u.UserName).IsUnique();

        builder.Property(u => u.PasswordHash).IsRequired();
        builder.Property(u => u.LastLogonDate).IsRequired();

        builder.HasMany(u => u.Watchpoints)
            .WithOne()
            .HasForeignKey(w => w.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(u => u.Watchpoints)
            .HasField("_watchpoints")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
