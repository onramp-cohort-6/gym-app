using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Configurations;

public sealed class WorkspaceMembershipConfiguration : IEntityTypeConfiguration<WorkspaceMembership>
{
    public void Configure(EntityTypeBuilder<WorkspaceMembership> builder)
    {
        builder.ToTable("WorkspaceMemberships");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        // One Pending or Active membership per user per workspace (ER v4.2): a Rejected or Left user may join again,
        // so older rows of the same pair stay as history.
        builder.HasIndex(x => new { x.UserId, x.WorkspaceId })
            .IsUnique()
            .HasFilter("\"Status\" IN ('Pending', 'Active')");

        // The partial index below cannot serve the foreign key, so the plain one stays.
        builder.HasIndex(x => x.WorkspaceId);

        // Counts the members one member brought in (Recruiter badge, referral points).
        builder.HasIndex(x => new { x.WorkspaceId, x.ReferredByUserId })
            .HasFilter("\"ReferredByUserId\" IS NOT NULL");

        builder.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Workspace)
            .WithMany()
            .HasForeignKey(x => x.WorkspaceId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Role)
            .WithMany()
            .HasForeignKey(x => x.RoleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired()
            .HasDefaultValue(MembershipStatus.Active);
        builder.Property(x => x.JoinSource).HasConversion<string>().HasMaxLength(20).IsRequired()
            .HasDefaultValue(JoinSource.Code);
        builder.Property(x => x.IsActive).IsRequired();
        builder.Property(x => x.JoinedAt).IsRequired();
        builder.Property(x => x.HideRequestedByMember).IsRequired().HasDefaultValue(false);
        builder.Property(x => x.HideRequestedByGym).IsRequired().HasDefaultValue(false);

        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.CreatedBy);
        builder.Property(x => x.UpdatedAt);
        builder.Property(x => x.UpdatedBy);
    }
}
