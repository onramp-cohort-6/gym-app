using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Configurations;

public sealed class WorkspaceConfiguration : IEntityTypeConfiguration<Workspace>
{
    public void Configure(EntityTypeBuilder<Workspace> builder)
    {
        builder.ToTable("Workspaces");
        builder.Property<uint>("xmin").HasColumnType("xid").ValueGeneratedOnAddOrUpdate().IsConcurrencyToken();

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.Name).IsRequired().HasMaxLength(200);

        builder.Property(x => x.DisplayName).HasMaxLength(200);
        builder.Property(x => x.LogoUrl).HasMaxLength(500);
        builder.Property(x => x.TimeZone).HasMaxLength(100);
        builder.Property(x => x.Currency).HasMaxLength(3);

        builder.Property(x => x.IsSuspended).IsRequired().HasDefaultValue(false);
        builder.Property(x => x.SuspendedAt);
        builder.Property(x => x.SuspendedBy);
        builder.Property(x => x.SuspensionReason).HasMaxLength(500);
        builder.Ignore(x => x.IsUsable);
        builder.Ignore(x => x.IsGym);

        builder.Property(x => x.PasswordChangeRequiredSince);
        builder.Property(x => x.MfaResetDelegated).IsRequired().HasDefaultValue(false);
        builder.Property(x => x.AllowedDomains)
            .IsRequired()
            .HasDefaultValueSql("'{}'")
            // Compare by content: without it the model differ sees the seeded workspace's empty
            // list as "changed" on every build (reference equality) and EF refuses to migrate.
            .Metadata.SetValueComparer(new Microsoft.EntityFrameworkCore.ChangeTracking.ValueComparer<List<string>>(
                (a, b) => a != null && b != null && a.SequenceEqual(b),
                c => c.Aggregate(0, (h, v) => HashCode.Combine(h, v.GetHashCode())),
                c => c.ToList()));

        builder.Property(x => x.Kind)
            .HasConversion<int>()
            .IsRequired()
            .HasDefaultValue(WorkspaceKind.Personal);

        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.CreatedBy);
        builder.Property(x => x.UpdatedAt);
        builder.Property(x => x.UpdatedBy);
    }
}
