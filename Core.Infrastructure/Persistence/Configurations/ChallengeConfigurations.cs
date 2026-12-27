using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Core.Domain.Challenges;
using Core.Domain.Identity;
using Core.Domain.Media;
using Core.Domain.Points;

namespace Core.Infrastructure.Persistence.Configurations;

// M2.0-B: challenges (ER v4.2, Module 5). Every table belongs to one gym (cascade from Workspaces). Rewards go
// with their challenge. Participants are history, so their links are NO ACTION, like the links to Users, Badges,
// MediaAssets and PointTransactions; a gym delete still cascades because PostgreSQL checks NO ACTION only at the
// end of the statement.

public sealed class ChallengeConfiguration : IEntityTypeConfiguration<Challenge>
{
    public void Configure(EntityTypeBuilder<Challenge> builder)
    {
        builder.ToTable("Challenges", t => t.HasCheckConstraint("CK_Challenges_EndsAt", "\"EndsAt\" > \"StartsAt\""));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<MediaAsset>().WithMany().HasForeignKey(x => x.MediaAssetId).OnDelete(DeleteBehavior.NoAction);

        builder.Property(x => x.Title).IsRequired().HasMaxLength(Challenge.TitleMaxLength);
        builder.Property(x => x.Description).IsRequired();
        builder.Property(x => x.Metric).HasConversion<string>().HasMaxLength(20).IsRequired()
            .HasDefaultValue(ChallengeMetric.CheckIns);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired()
            .HasDefaultValue(ChallengeStatus.Draft);

        // The member list by status and the job that ends challenges.
        builder.HasIndex(x => new { x.WorkspaceId, x.Status, x.EndsAt });
    }
}

public sealed class ChallengeRewardConfiguration : IEntityTypeConfiguration<ChallengeReward>
{
    public void Configure(EntityTypeBuilder<ChallengeReward> builder)
    {
        builder.ToTable("ChallengeRewards", t =>
        {
            t.HasCheckConstraint("CK_ChallengeRewards_Rank", $"\"Rank\" BETWEEN 1 AND {ChallengeReward.MaxRank}");
            t.HasCheckConstraint("CK_ChallengeRewards_BonusPoints", $"\"BonusPoints\" > {ChallengeReward.BonusPointsMustExceed}");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Challenge>().WithMany().HasForeignKey(x => x.ChallengeId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Badge>().WithMany().HasForeignKey(x => x.BadgeId).OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(x => new { x.ChallengeId, x.Rank }).IsUnique();
    }
}

public sealed class ChallengeParticipantConfiguration : IEntityTypeConfiguration<ChallengeParticipant>
{
    public void Configure(EntityTypeBuilder<ChallengeParticipant> builder)
    {
        builder.ToTable("ChallengeParticipants", t =>
        {
            t.HasCheckConstraint("CK_ChallengeParticipants_Score", "\"Score\" >= 0");
            t.HasCheckConstraint("CK_ChallengeParticipants_FinalRank", "\"FinalRank\" IS NULL OR \"FinalRank\" >= 1");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Challenge>().WithMany().HasForeignKey(x => x.ChallengeId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<PointTransaction>().WithMany().HasForeignKey(x => x.RewardTransactionId).OnDelete(DeleteBehavior.NoAction);

        builder.Property(x => x.Score).IsRequired().HasDefaultValue(0);

        // A member joins a challenge once, and one ledger row pays at most one participant.
        builder.HasIndex(x => new { x.ChallengeId, x.UserId }).IsUnique();
        builder.HasIndex(x => x.RewardTransactionId).IsUnique().HasFilter("\"RewardTransactionId\" IS NOT NULL");
    }
}
