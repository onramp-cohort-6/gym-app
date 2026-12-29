using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Core.Domain.CheckIns;
using Core.Domain.Comeback;
using Core.Domain.Identity;
using Core.Domain.Notifications;

namespace Core.Infrastructure.Persistence.Configurations;

// M10.5-B: the Comeback Engine (ER v4.2, Module 10). Cases are history, so their links to users and rules are NO ACTION;
// a gym delete still cascades because PostgreSQL checks NO ACTION only at the end of the statement.

public sealed class ComebackRuleConfiguration : IEntityTypeConfiguration<ComebackRule>
{
    public void Configure(EntityTypeBuilder<ComebackRule> builder)
    {
        builder.ToTable("ComebackRules");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(ComebackRule.NameMaxLength);
        builder.Property(x => x.MessageTemplate).IsRequired();
        builder.HasIndex(x => x.WorkspaceId);
    }
}

public sealed class ComebackCaseConfiguration : IEntityTypeConfiguration<ComebackCase>
{
    public void Configure(EntityTypeBuilder<ComebackCase> builder)
    {
        builder.ToTable("ComebackCases");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.ApprovedByUserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<ComebackRule>().WithMany().HasForeignKey(x => x.RuleId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<Notification>().WithMany().HasForeignKey(x => x.NotificationId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne<CheckIn>().WithMany().HasForeignKey(x => x.ReturnCheckInId).OnDelete(DeleteBehavior.SetNull);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.StudyGroup).HasConversion<string>().HasMaxLength(20);

        // One open case per member and gym, also when two scans run at once.
        builder.HasIndex(x => new { x.WorkspaceId, x.UserId }).IsUnique()
            .HasFilter("\"Status\" IN ('PendingApproval', 'Approved', 'Sent', 'Tracking')")
            .HasDatabaseName("IX_ComebackCases_OpenPerMember");
        builder.HasIndex(x => new { x.WorkspaceId, x.Status, x.DetectedAt });
    }
}
