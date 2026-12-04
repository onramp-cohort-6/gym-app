using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Configurations;

public sealed class MfaResetRequestConfiguration : IEntityTypeConfiguration<MfaResetRequest>
{
    public void Configure(EntityTypeBuilder<MfaResetRequest> builder)
    {
        builder.ToTable("MfaResetRequests");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.UserId).IsRequired();
        builder.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(x => x.CancelTokenHash).IsRequired().HasMaxLength(128);
        builder.Property(x => x.Status).HasConversion<int>().IsRequired();
        builder.Property(x => x.CompletesAt).IsRequired();
        builder.Property(x => x.LockedUntil);
        builder.Property(x => x.ResolvedAt);
        builder.Property(x => x.ResolvedReason).HasMaxLength(50);

        // One open (Pending = 1 or Processing = 2) request per user, enforced by the database.
        builder.HasIndex(x => x.UserId)
            .IsUnique()
            .HasDatabaseName("IX_MfaResetRequests_UserId_Open")
            .HasFilter("\"Status\" IN (1, 2)");

        // The cancel page looks a request up by the hash of the emailed token.
        builder.HasIndex(x => x.CancelTokenHash).IsUnique();

        // The completion job's "what is due" scan.
        builder.HasIndex(x => new { x.Status, x.CompletesAt });

        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.CreatedBy);
        builder.Property(x => x.UpdatedAt);
        builder.Property(x => x.UpdatedBy);
    }
}
