using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Configurations;

public sealed class AppSettingsConfiguration : IEntityTypeConfiguration<AppSettings>
{
    public void Configure(EntityTypeBuilder<AppSettings> builder)
    {
        builder.ToTable("AppSettings");
        builder.Property<uint>("xmin").HasColumnType("xid").ValueGeneratedOnAddOrUpdate().IsConcurrencyToken();

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.RequireEmailVerification).IsRequired();
        builder.Property(x => x.ForceEmailVerificationAtSignIn).IsRequired().HasDefaultValue(false);
        builder.Property(x => x.MfaFeatureEnabled).IsRequired();
        builder.Property(x => x.TokensValidAfter);
        builder.Property(x => x.SetupCompleted).IsRequired().HasDefaultValue(false);
        builder.Property(x => x.MfaTotpEnabled).IsRequired().HasDefaultValue(true);
        builder.Property(x => x.MfaEmailEnabled).IsRequired().HasDefaultValue(true);
        builder.Property(x => x.MfaSmsEnabled).IsRequired().HasDefaultValue(true);
        builder.Property(x => x.MfaWhatsAppEnabled).IsRequired().HasDefaultValue(true);
        builder.Property(x => x.MfaPushEnabled).IsRequired().HasDefaultValue(true);
        builder.Property(x => x.MfaRetiringChannel).HasConversion<int?>();
        builder.Property(x => x.MfaRetireDeadline);

        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.CreatedBy);
        builder.Property(x => x.UpdatedAt);
        builder.Property(x => x.UpdatedBy);
    }
}
