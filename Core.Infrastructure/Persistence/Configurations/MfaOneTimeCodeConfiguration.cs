using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Configurations;

public sealed class MfaOneTimeCodeConfiguration : IEntityTypeConfiguration<MfaOneTimeCode>
{
    public void Configure(EntityTypeBuilder<MfaOneTimeCode> builder)
    {
        builder.ToTable("MfaOneTimeCodes");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.UserId).IsRequired();

        builder.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(x => x.Channel).IsRequired();

        builder.Property(x => x.CodeHash).IsRequired();

        // Not unique — unlike RefreshToken/RecoveryCode hashes, a 6-digit code has a small
        // enough keyspace that a hash collision across different users/times is plausible.
        builder.HasIndex(x => new { x.UserId, x.Channel, x.CodeHash });

        builder.Property(x => x.ExpiresAt).IsRequired();
        builder.Property(x => x.UsedAt);

        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.CreatedBy);
        builder.Property(x => x.UpdatedAt);
        builder.Property(x => x.UpdatedBy);
    }
}
