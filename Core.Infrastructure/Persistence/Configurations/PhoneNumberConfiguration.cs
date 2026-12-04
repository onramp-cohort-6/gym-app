using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Configurations;

public sealed class PhoneNumberConfiguration : IEntityTypeConfiguration<PhoneNumber>
{
    public void Configure(EntityTypeBuilder<PhoneNumber> builder)
    {
        builder.ToTable("PhoneNumbers");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.UserId)
            .IsRequired();

        builder.HasOne(x => x.User)
            .WithMany(x => x.PhoneNumbers)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(x => x.Name)
            .HasMaxLength(50);

        builder.Property(x => x.DialCode)
            .HasMaxLength(50);

        builder.Property(x => x.Number)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.NormalizedNumber)
            .HasMaxLength(20);

        // A confirmed number belongs to one account only (it is a sign-in identifier). Unconfirmed rows hold no value.
        builder.HasIndex(x => x.NormalizedNumber)
            .IsUnique()
            .HasDatabaseName("IX_PhoneNumbers_NormalizedNumber")
            .HasFilter("\"IsVerified\" AND \"NormalizedNumber\" IS NOT NULL");

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.CreatedBy);

        builder.Property(x => x.UpdatedAt);

        builder.Property(x => x.UpdatedBy);
    }
}
