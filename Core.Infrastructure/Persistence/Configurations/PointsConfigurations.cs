using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Core.Domain.CheckIns;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Domain.Points;

namespace Core.Infrastructure.Persistence.Configurations;

public sealed class LevelConfiguration : IEntityTypeConfiguration<Level>
{
    public void Configure(EntityTypeBuilder<Level> builder)
    {
        builder.ToTable("Levels");
        builder.HasKey(x => x.LevelNumber);
        builder.Property(x => x.LevelNumber).ValueGeneratedNever();

        builder.Property(x => x.Name).IsRequired().HasMaxLength(50);
        builder.Property(x => x.MinLifetimePoints).IsRequired();
    }
}

public sealed class BadgeConfiguration : IEntityTypeConfiguration<Badge>
{
    public void Configure(EntityTypeBuilder<Badge> builder)
    {
        builder.ToTable("Badges");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Code).IsRequired().HasMaxLength(50);
        builder.HasIndex(x => x.Code).IsUnique();
        builder.Property(x => x.Name).IsRequired().HasMaxLength(100);
        builder.Property(x => x.Description).IsRequired().HasMaxLength(500);
        builder.Property(x => x.IconKey).IsRequired().HasMaxLength(100);
    }
}

// M4.0-B: check-in, points, badges and leaderboards (ER v4.2, Module 4). Every table belongs to one gym (cascade
// from Workspaces). Links to Users and between these tables use NO ACTION: history is never deleted by accident,
// and a gym delete still cascades because PostgreSQL checks NO ACTION only at the end of the statement.

public sealed class CheckInConfiguration : IEntityTypeConfiguration<CheckIn>
{
    public void Configure(EntityTypeBuilder<CheckIn> builder)
    {
        builder.ToTable("CheckIns", t =>
        {
            t.HasCheckConstraint("CK_CheckIns_DistanceMeters", "\"DistanceMeters\" IS NULL OR \"DistanceMeters\" >= 0");
            t.HasCheckConstraint("CK_CheckIns_RefusalReason", "(\"Status\" = 'Refused') = (\"RefusalReason\" IS NOT NULL)");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.CorrectedByUserId).OnDelete(DeleteBehavior.NoAction);

        builder.Property(x => x.LocalDate).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.RefusalReason).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.Method).HasConversion<string>().HasMaxLength(20).IsRequired()
            .HasDefaultValue(CheckInMethod.Qr);
        builder.Property(x => x.Latitude).HasPrecision(9, 6);
        builder.Property(x => x.Longitude).HasPrecision(9, 6);
        builder.Property(x => x.CorrectionReason).HasMaxLength(CheckIn.CorrectionReasonMaxLength);

        // One accepted check-in per member, gym and gym-local day. Refused attempts are history and may repeat.
        builder.HasIndex(x => new { x.WorkspaceId, x.UserId, x.LocalDate }).IsUnique().HasFilter("\"Status\" = 'Accepted'");
        builder.HasIndex(x => new { x.WorkspaceId, x.CheckedInAt });
        builder.HasIndex(x => new { x.WorkspaceId, x.UserId, x.CheckedInAt });
    }
}

public sealed class PointRuleConfiguration : IEntityTypeConfiguration<PointRule>
{
    public void Configure(EntityTypeBuilder<PointRule> builder)
    {
        builder.ToTable("PointRules", t => t.HasCheckConstraint("CK_PointRules_Points", "\"Points\" >= 0"));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);

        builder.Property(x => x.Code).IsRequired().HasMaxLength(PointRule.CodeMaxLength);
        builder.Property(x => x.IsEnabled).IsRequired().HasDefaultValue(true);
        builder.HasIndex(x => new { x.WorkspaceId, x.Code }).IsUnique();
    }
}

public sealed class DoublePointsWindowConfiguration : IEntityTypeConfiguration<DoublePointsWindow>
{
    public void Configure(EntityTypeBuilder<DoublePointsWindow> builder)
    {
        builder.ToTable("DoublePointsWindows", t =>
        {
            t.HasCheckConstraint("CK_DoublePointsWindows_Period", "\"EndsAt\" > \"StartsAt\"");
            t.HasCheckConstraint("CK_DoublePointsWindows_Multiplier", "\"Multiplier\" >= 1");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);

        builder.Property(x => x.Name).IsRequired().HasMaxLength(DoublePointsWindow.NameMaxLength);
        builder.Property(x => x.Multiplier).IsRequired().HasDefaultValue(DoublePointsWindow.DefaultMultiplier);
        builder.HasIndex(x => new { x.WorkspaceId, x.StartsAt, x.EndsAt });
    }
}

public sealed class PointTransactionConfiguration : IEntityTypeConfiguration<PointTransaction>
{
    public void Configure(EntityTypeBuilder<PointTransaction> builder)
    {
        builder.ToTable("PointTransactions", t =>
        {
            t.HasCheckConstraint("CK_PointTransactions_Multiplier", "\"Multiplier\" IS NULL OR \"Multiplier\" >= 1");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.AwardedByUserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<PointRule>().WithMany().HasForeignKey(x => x.RuleId).OnDelete(DeleteBehavior.NoAction);

        builder.Property(x => x.Multiplier).HasPrecision(5, 2);
        builder.Property(x => x.Reason).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Note).HasMaxLength(PointTransaction.NoteMaxLength);
        builder.Property(x => x.SourceType).HasMaxLength(PointTransaction.SourceTypeMaxLength);
        builder.Property(x => x.IdempotencyKey).IsRequired().HasMaxLength(PointTransaction.IdempotencyKeyMaxLength);
        builder.HasIndex(x => x.IdempotencyKey).IsUnique();

        // History of one member, newest first; and the monthly leaderboard sum over the whole gym.
        builder.HasIndex(x => new { x.WorkspaceId, x.UserId, x.OccurredAt }).IsDescending(false, false, true);
        builder.HasIndex(x => new { x.WorkspaceId, x.OccurredAt }).IncludeProperties(x => new { x.UserId, x.Points });
    }
}

public sealed class MemberPointsConfiguration : IEntityTypeConfiguration<MemberPoints>
{
    public void Configure(EntityTypeBuilder<MemberPoints> builder)
    {
        builder.ToTable("MemberPoints", t =>
        {
            t.HasCheckConstraint("CK_MemberPoints_Balance", "\"Balance\" >= 0");
            t.HasCheckConstraint("CK_MemberPoints_LifetimePoints", "\"LifetimePoints\" >= 0");
            t.HasCheckConstraint("CK_MemberPoints_EarnedToday", "\"EarnedToday\" >= 0");
        });
        builder.HasKey(x => new { x.WorkspaceId, x.UserId });
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<Level>().WithMany().HasForeignKey(x => x.LevelNumber).OnDelete(DeleteBehavior.NoAction);

        builder.Property(x => x.LevelNumber).IsRequired().HasDefaultValue(1);
        builder.Property(x => x.Balance).IsRequired().HasDefaultValue(0);
        builder.Property(x => x.LifetimePoints).IsRequired().HasDefaultValue(0);
        builder.Property(x => x.StreakWeeks).IsRequired().HasDefaultValue(0);
        builder.Property(x => x.BestStreakWeeks).IsRequired().HasDefaultValue(0);
        builder.Property(x => x.EarnedToday).IsRequired().HasDefaultValue(0);

        // The all-time leaderboard.
        builder.HasIndex(x => new { x.WorkspaceId, x.LifetimePoints }).IsDescending(false, true);
    }
}

public sealed class UserBadgeConfiguration : IEntityTypeConfiguration<UserBadge>
{
    public void Configure(EntityTypeBuilder<UserBadge> builder)
    {
        builder.ToTable("UserBadges");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<Badge>().WithMany().HasForeignKey(x => x.BadgeId).OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(x => new { x.WorkspaceId, x.UserId, x.BadgeId }).IsUnique();
    }
}

public sealed class LeaderboardSnapshotConfiguration : IEntityTypeConfiguration<LeaderboardSnapshot>
{
    public void Configure(EntityTypeBuilder<LeaderboardSnapshot> builder)
    {
        builder.ToTable("LeaderboardSnapshots", t => t.HasCheckConstraint("CK_LeaderboardSnapshots_Period", "\"PeriodEnd\" >= \"PeriodStart\""));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);

        builder.Property(x => x.Period).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.HasMany(x => x.Entries).WithOne().HasForeignKey(e => e.SnapshotId).OnDelete(DeleteBehavior.Cascade);

        // A month is closed once per gym.
        builder.HasIndex(x => new { x.WorkspaceId, x.Period, x.PeriodStart }).IsUnique();
    }
}

public sealed class LeaderboardEntryConfiguration : IEntityTypeConfiguration<LeaderboardEntry>
{
    public void Configure(EntityTypeBuilder<LeaderboardEntry> builder)
    {
        builder.ToTable("LeaderboardEntries", t => t.HasCheckConstraint("CK_LeaderboardEntries_Rank", "\"Rank\" >= 1"));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(x => new { x.SnapshotId, x.UserId }).IsUnique();
        builder.HasIndex(x => new { x.SnapshotId, x.Rank });
    }
}
