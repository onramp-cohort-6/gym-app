using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Configurations;

public sealed class MfaSettingsConfiguration : IEntityTypeConfiguration<MfaSettings>
{
    public void Configure(EntityTypeBuilder<MfaSettings> builder)
    {
        builder.ToTable("MfaSettings");

        // Shared-key one-to-one: UserId is both this table's PK and its FK to Users.Id.
        builder.HasKey(x => x.UserId);

        builder.Property(x => x.IsTotpMfaEnabled).IsRequired();
        builder.Property(x => x.TotpSecretEncrypted);
        builder.Property(x => x.TotpEnabledAt);

        builder.Property(x => x.PreferredMfaChannel).IsRequired();
        builder.Property(x => x.IsEmailMfaEnabled).IsRequired();
        builder.Property(x => x.IsSmsMfaEnabled).IsRequired();
        builder.Property(x => x.IsWhatsAppMfaEnabled).IsRequired();
        builder.Property(x => x.IsPushMfaEnabled).IsRequired();
        builder.Property(x => x.DevicePushToken).HasMaxLength(512);
    }
}
