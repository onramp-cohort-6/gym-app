using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Configurations;

public sealed class ConsumedMfaChallengeConfiguration : IEntityTypeConfiguration<ConsumedMfaChallenge>
{
    public void Configure(EntityTypeBuilder<ConsumedMfaChallenge> builder)
    {
        builder.ToTable("ConsumedMfaChallenges");

        // The token's jti is the key: a second insert of the same jti is the "already redeemed" signal.
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.ExpiresAt).IsRequired();
        builder.Property(x => x.ConsumedAt).IsRequired();

        // The retention purge deletes by expiry.
        builder.HasIndex(x => x.ExpiresAt);
    }
}
