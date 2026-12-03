using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");
        builder.Property<uint>("xmin").HasColumnType("xid").ValueGeneratedOnAddOrUpdate().IsConcurrencyToken();

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        // Nullable (S4b: username-only users); the unique index below ignores NULLs in PostgreSQL.
        // citext: comparisons and the unique index are case-insensitive, so A@x.com and a@x.com are one
        // account. The index ignores soft-deleted rows so a deleted user no longer blocks re-registration.
        builder.Property(x => x.Email).HasColumnType("citext");

        builder.HasIndex(x => x.Email)
            .IsUnique()
            .HasFilter("\"IsDeleted\" = false");

        builder.Property(x => x.PasswordHash)
            .IsRequired();

        builder.Property(x => x.IsActive)
            .IsRequired();

        builder.Property(x => x.IsDeleted)
            .IsRequired();

        builder.Property(x => x.IsPlatformAdmin)
            .IsRequired();

        builder.Property(x => x.MustChangeCredentials)
            .IsRequired();

        builder.Property(x => x.IsAssistant).IsRequired().HasDefaultValue(false);

        // No model default: the migration backfills existing rows with true; new rows always carry the value.
        builder.Property(x => x.HasLocalPassword).IsRequired();

        builder.Property(x => x.MustChangePassword)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(x => x.PasswordChangedAt);

        builder.Property(x => x.LastWorkspaceId);

        builder.HasOne(x => x.LastWorkspace)
            .WithMany()
            .HasForeignKey(x => x.LastWorkspaceId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Property(x => x.ProfilePicUrl);
        builder.Property(x => x.Username).HasMaxLength(100);
        builder.Property(x => x.UsernameNormalized).HasMaxLength(100);

        builder.HasIndex(x => x.UsernameNormalized)
            .IsUnique()
            .HasDatabaseName("IX_Users_UsernameNormalized")
            .HasFilter("\"UsernameNormalized\" IS NOT NULL AND \"IsDeleted\" = false");
        builder.Property(x => x.DateOfBirth).HasMaxLength(10);

        builder.Property(x => x.FirstName).HasMaxLength(100);
        builder.Property(x => x.LastName).HasMaxLength(100);

        builder.Property(x => x.EmailVerified).IsRequired();

        builder.Property(x => x.Gender);

        // MfaSettings now lives in its own table (see MfaSettingsConfiguration) — a genuine
        // one-to-one, shared-key relationship (MfaSettings.UserId is both its PK and the FK
        // here), not table-split. Cascade delete: deleting a User removes its MfaSettings row.
        builder.HasOne(x => x.Mfa)
            .WithOne()
            .HasForeignKey<MfaSettings>(m => m.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Same shared-key one-to-one pattern as Mfa above.
        builder.HasOne(x => x.Notifications)
            .WithOne()
            .HasForeignKey<NotificationSettings>(n => n.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Addresses)
            .WithOne(x => x.User)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.SocialLinks)
            .WithOne(x => x.User)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.PhoneNumbers)
            .WithOne(x => x.User)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.CreatedBy);

        builder.Property(x => x.UpdatedAt);

        builder.Property(x => x.UpdatedBy);
    }
}
