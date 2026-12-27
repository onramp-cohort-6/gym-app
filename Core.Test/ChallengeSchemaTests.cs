using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Core.Domain.Challenges;
using Core.Domain.Identity;
using Core.Domain.Points;
using Core.Infrastructure.Persistence;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// M2.0-B schema (ER v4.2, Module 5): challenges, rank rewards and participants on the real database: defaults,
/// the unique keys, the checks, delete behaviour and the gym filter.
/// </summary>
[Collection("Integration")]
public sealed class ChallengeSchemaTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private CoreDbContext Db(Guid workspaceId)
    {
        var scope = new TenantScope(NullLogger<TenantScope>.Instance);
        scope.UseWorkspace(workspaceId);
        return new(new DbContextOptionsBuilder<CoreDbContext>().UseNpgsql(pg.ConnectionString).Options, scope);
    }

    private async Task<(Workspace Gym, User Member)> SeedGymAndMemberAsync()
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"c-{Uid()}" };
        var member = new User { Id = Guid.NewGuid(), Email = $"c-{Uid()}@test.local", PasswordHash = "x", IsActive = true };
        await using var seed = SeedDb();
        seed.Workspaces.Add(gym);
        seed.Users.Add(member);
        await seed.SaveChangesAsync();
        return (gym, member);
    }

    private static Challenge NewChallenge(Guid gymId, Guid creatorId) => new()
    {
        Id = Guid.NewGuid(), WorkspaceId = gymId, Title = "January", Description = "Visit often",
        StartsAt = DateTimeOffset.UtcNow, EndsAt = DateTimeOffset.UtcNow.AddDays(30), CreatedByUserId = creatorId,
    };

    private static ChallengeReward NewReward(Guid gymId, Guid challengeId, int rank = 1, int bonus = 100) => new()
    {
        Id = Guid.NewGuid(), WorkspaceId = gymId, ChallengeId = challengeId, Rank = rank, BonusPoints = bonus,
    };

    private static ChallengeParticipant NewParticipant(Guid gymId, Guid challengeId, Guid userId) => new()
    {
        Id = Guid.NewGuid(), WorkspaceId = gymId, ChallengeId = challengeId, UserId = userId, JoinedAt = DateTimeOffset.UtcNow,
    };

    private async Task<Guid> SeedChallengeAsync(Guid gymId, Guid creatorId)
    {
        var challenge = NewChallenge(gymId, creatorId);
        await using var db = Db(gymId);
        db.Challenges.Add(challenge);
        await db.SaveChangesAsync();
        return challenge.Id;
    }

    private async Task AssertRefusedAsync(Guid gymId, object row)
    {
        await using var db = Db(gymId);
        db.Add(row);
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    /// <summary>A new challenge is a Draft that counts check-ins; a new participant has score 0, no rank and no payment.</summary>
    [Fact]
    public async Task Defaults_are_applied()
    {
        var (gym, member) = await SeedGymAndMemberAsync();
        var challengeId = await SeedChallengeAsync(gym.Id, member.Id);
        await using (var db = Db(gym.Id))
        {
            db.ChallengeParticipants.Add(NewParticipant(gym.Id, challengeId, member.Id));
            await db.SaveChangesAsync();
        }

        await using var read = Db(gym.Id);
        var challenge = await read.Challenges.SingleAsync();
        Assert.Equal((ChallengeStatus.Draft, ChallengeMetric.CheckIns), (challenge.Status, challenge.Metric));
        var participant = await read.ChallengeParticipants.SingleAsync();
        Assert.Equal(0, participant.Score);
        Assert.Null(participant.FinalRank);
        Assert.Null(participant.RewardTransactionId);
    }

    /// <summary>A member joins a challenge once, and a challenge has one reward per rank.</summary>
    [Fact]
    public async Task Participant_and_reward_rank_are_unique_per_challenge()
    {
        var (gym, member) = await SeedGymAndMemberAsync();
        var challengeId = await SeedChallengeAsync(gym.Id, member.Id);
        await using (var db = Db(gym.Id))
        {
            db.ChallengeParticipants.Add(NewParticipant(gym.Id, challengeId, member.Id));
            db.ChallengeRewards.Add(NewReward(gym.Id, challengeId));
            await db.SaveChangesAsync();
        }

        await AssertRefusedAsync(gym.Id, NewParticipant(gym.Id, challengeId, member.Id));
        await AssertRefusedAsync(gym.Id, NewReward(gym.Id, challengeId));
    }

    /// <summary>A challenge must end after it starts; a reward is for rank 1 to 3 with more than 30 points; score and rank cannot be below range.</summary>
    [Fact]
    public async Task Checks_are_enforced()
    {
        var (gym, member) = await SeedGymAndMemberAsync();
        var challengeId = await SeedChallengeAsync(gym.Id, member.Id);

        var backwards = NewChallenge(gym.Id, member.Id);
        backwards.EndsAt = backwards.StartsAt;
        await AssertRefusedAsync(gym.Id, backwards);
        await AssertRefusedAsync(gym.Id, NewReward(gym.Id, challengeId, rank: 0));
        await AssertRefusedAsync(gym.Id, NewReward(gym.Id, challengeId, rank: 4));
        await AssertRefusedAsync(gym.Id, NewReward(gym.Id, challengeId, bonus: 30));

        var negativeScore = NewParticipant(gym.Id, challengeId, member.Id);
        negativeScore.Score = -1;
        await AssertRefusedAsync(gym.Id, negativeScore);
        var zeroRank = NewParticipant(gym.Id, challengeId, member.Id);
        zeroRank.FinalRank = 0;
        await AssertRefusedAsync(gym.Id, zeroRank);
    }

    /// <summary>The bonus points to a real ledger row, and one row pays at most one participant.</summary>
    [Fact]
    public async Task Reward_payment_links_one_ledger_row()
    {
        var (gym, member) = await SeedGymAndMemberAsync();
        var first = await SeedChallengeAsync(gym.Id, member.Id);
        var second = await SeedChallengeAsync(gym.Id, member.Id);
        var bonus = new PointTransaction
        {
            Id = Guid.NewGuid(), WorkspaceId = gym.Id, UserId = member.Id, Points = 100, Reason = PointReason.ChallengeBonus,
            IdempotencyKey = Guid.NewGuid().ToString(), OccurredAt = DateTimeOffset.UtcNow,
        };
        var paid = NewParticipant(gym.Id, first, member.Id);
        paid.RewardTransactionId = bonus.Id;
        await using (var db = Db(gym.Id))
        {
            db.PointTransactions.Add(bonus);
            db.ChallengeParticipants.Add(paid);
            await db.SaveChangesAsync();
        }

        var again = NewParticipant(gym.Id, second, member.Id);
        again.RewardTransactionId = bonus.Id;
        await AssertRefusedAsync(gym.Id, again);
        again.RewardTransactionId = Guid.NewGuid();
        await AssertRefusedAsync(gym.Id, again);
    }

    /// <summary>Deleting a challenge removes its rewards, and is refused while it has participants.</summary>
    [Fact]
    public async Task Deleting_a_challenge_removes_rewards_but_not_participants()
    {
        var (gym, member) = await SeedGymAndMemberAsync();
        var draft = await SeedChallengeAsync(gym.Id, member.Id);
        var joined = await SeedChallengeAsync(gym.Id, member.Id);
        await using (var db = Db(gym.Id))
        {
            db.ChallengeRewards.Add(NewReward(gym.Id, draft));
            db.ChallengeParticipants.Add(NewParticipant(gym.Id, joined, member.Id));
            await db.SaveChangesAsync();
        }

        await using var check = Db(gym.Id);
        await check.Challenges.Where(c => c.Id == draft).ExecuteDeleteAsync();
        Assert.False(await check.ChallengeRewards.AnyAsync());
        await Assert.ThrowsAsync<Npgsql.PostgresException>(() => check.Challenges.Where(c => c.Id == joined).ExecuteDeleteAsync());
    }

    /// <summary>The gym filter hides another gym's challenges, rewards and participants.</summary>
    [Fact]
    public async Task Another_gyms_challenge_rows_are_hidden()
    {
        var (gymA, member) = await SeedGymAndMemberAsync();
        var (gymB, _) = await SeedGymAndMemberAsync();
        var challengeId = await SeedChallengeAsync(gymA.Id, member.Id);
        await using (var db = Db(gymA.Id))
        {
            db.ChallengeRewards.Add(NewReward(gymA.Id, challengeId));
            db.ChallengeParticipants.Add(NewParticipant(gymA.Id, challengeId, member.Id));
            await db.SaveChangesAsync();
        }

        await using var other = Db(gymB.Id);
        Assert.False(await other.Challenges.AnyAsync());
        Assert.False(await other.ChallengeRewards.AnyAsync());
        Assert.False(await other.ChallengeParticipants.AnyAsync());
    }
}
