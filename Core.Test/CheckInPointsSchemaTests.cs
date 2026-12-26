using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Core.Domain.Bookings;
using Core.Domain.CheckIns;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Domain.Points;
using Core.Infrastructure.Persistence;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// M4.0-B schema (ER v4.2, Module 4): check-ins, point rules, the points ledger, member points, user badges and
/// leaderboards on the real database: defaults, the one-accepted-check-in-per-day rule, the idempotency key,
/// the balance checks, the unique rows and the gym filter.
/// </summary>
[Collection("Integration")]
public sealed class CheckInPointsSchemaTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private CoreDbContext Db(TenantScope scope)
        => new(new DbContextOptionsBuilder<CoreDbContext>().UseNpgsql(pg.ConnectionString).Options, scope);

    private TenantScope ScopeFor(Guid workspaceId)
    {
        var scope = new TenantScope(NullLogger<TenantScope>.Instance);
        scope.UseWorkspace(workspaceId);
        return scope;
    }

    private async Task<(Workspace Gym, User Member)> SeedGymAndMemberAsync()
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"p-{Uid()}" };
        var member = new User { Id = Guid.NewGuid(), Email = $"p-{Uid()}@test.local", PasswordHash = "x", IsActive = true };
        await using var seed = SeedDb();
        seed.Workspaces.Add(gym);
        seed.Users.Add(member);
        await seed.SaveChangesAsync();
        return (gym, member);
    }

    private static CheckIn NewCheckIn(Guid gymId, Guid userId, DateOnly day, CheckInStatus status = CheckInStatus.Accepted) => new()
    {
        Id = Guid.NewGuid(), WorkspaceId = gymId, UserId = userId, CheckedInAt = DateTimeOffset.UtcNow, LocalDate = day,
        Status = status,
        RefusalReason = status == CheckInStatus.Refused ? CheckInRefusalReason.TooFar : null,
    };

    private static PointTransaction NewTransaction(Guid gymId, Guid userId, int points, string? key = null) => new()
    {
        Id = Guid.NewGuid(), WorkspaceId = gymId, UserId = userId, Points = points, Reason = PointReason.StaffAward,
        IdempotencyKey = key ?? Guid.NewGuid().ToString(), OccurredAt = DateTimeOffset.UtcNow,
    };

    /// <summary>A new check-in is an accepted QR check-in; the gym settings carry the daily cap of 300.</summary>
    [Fact]
    public async Task Defaults_are_applied()
    {
        var (gym, member) = await SeedGymAndMemberAsync();
        var checkIn = new CheckIn
        {
            Id = Guid.NewGuid(), WorkspaceId = gym.Id, UserId = member.Id, CheckedInAt = DateTimeOffset.UtcNow,
            LocalDate = new DateOnly(2026, 12, 23),
        };
        await using (var db = Db(ScopeFor(gym.Id)))
        {
            db.CheckIns.Add(checkIn);
            db.GymSettings.Add(new GymSettings { WorkspaceId = gym.Id, JoinCode = Uid()[..8], CheckInQrToken = Uid() });
            db.MemberPoints.Add(new MemberPoints { WorkspaceId = gym.Id, UserId = member.Id });
            db.PointRules.Add(new PointRule { Id = Guid.NewGuid(), WorkspaceId = gym.Id, Code = PointRuleCodes.CheckIn, Points = 10 });
            await db.SaveChangesAsync();
        }

        await using var read = Db(ScopeFor(gym.Id));
        var saved = await read.CheckIns.SingleAsync(c => c.Id == checkIn.Id);
        Assert.Equal(CheckInStatus.Accepted, saved.Status);
        Assert.Equal(CheckInMethod.Qr, saved.Method);
        Assert.Null(saved.RefusalReason);
        Assert.Equal(300, (await read.GymSettings.SingleAsync()).DailyPointCap);
        var points = await read.MemberPoints.SingleAsync();
        Assert.Equal((0, 0, 1, 0, 0), (points.Balance, points.LifetimePoints, points.LevelNumber, points.StreakWeeks, points.EarnedToday));
        Assert.True((await read.PointRules.SingleAsync()).IsEnabled);
    }

    /// <summary>A member has one accepted check-in per gym-local day; refused attempts repeat freely and another day is fine.</summary>
    [Fact]
    public async Task Second_accepted_check_in_for_one_day_is_refused()
    {
        var (gym, member) = await SeedGymAndMemberAsync();
        var day = new DateOnly(2026, 12, 23);
        await using (var db = Db(ScopeFor(gym.Id)))
        {
            db.CheckIns.Add(NewCheckIn(gym.Id, member.Id, day));
            db.CheckIns.Add(NewCheckIn(gym.Id, member.Id, day, CheckInStatus.Refused));
            db.CheckIns.Add(NewCheckIn(gym.Id, member.Id, day, CheckInStatus.Refused));
            db.CheckIns.Add(NewCheckIn(gym.Id, member.Id, day.AddDays(1)));
            await db.SaveChangesAsync();
        }

        await using var second = Db(ScopeFor(gym.Id));
        second.CheckIns.Add(NewCheckIn(gym.Id, member.Id, day));
        await Assert.ThrowsAsync<DbUpdateException>(() => second.SaveChangesAsync());
    }

    /// <summary>A refused check-in must name its reason, and an accepted one must not.</summary>
    [Fact]
    public async Task Refusal_reason_goes_with_the_refused_status()
    {
        var (gym, member) = await SeedGymAndMemberAsync();
        var refusedWithout = NewCheckIn(gym.Id, member.Id, new DateOnly(2026, 12, 23), CheckInStatus.Refused);
        refusedWithout.RefusalReason = null;
        await using (var db = Db(ScopeFor(gym.Id)))
        {
            db.CheckIns.Add(refusedWithout);
            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }

        var acceptedWith = NewCheckIn(gym.Id, member.Id, new DateOnly(2026, 12, 24));
        acceptedWith.RefusalReason = CheckInRefusalReason.QrInvalid;
        await using var db2 = Db(ScopeFor(gym.Id));
        db2.CheckIns.Add(acceptedWith);
        await Assert.ThrowsAsync<DbUpdateException>(() => db2.SaveChangesAsync());
    }

    /// <summary>A booking can point to the accepted check-in that proves attendance, and not to one that does not exist.</summary>
    [Fact]
    public async Task Booking_check_in_is_a_real_check_in()
    {
        var (gym, member) = await SeedGymAndMemberAsync();
        var service = new Service { Id = Guid.NewGuid(), WorkspaceId = gym.Id, Name = "Yoga", Kind = ServiceKind.Class, DurationMinutes = 60, DefaultCapacity = 10 };
        var start = DateTimeOffset.UtcNow.AddDays(1);
        var session = new Session { Id = Guid.NewGuid(), WorkspaceId = gym.Id, ServiceId = service.Id, StartsAt = start, EndsAt = start.AddHours(1), Capacity = 10 };
        var checkIn = NewCheckIn(gym.Id, member.Id, new DateOnly(2026, 12, 23));
        await using (var db = Db(ScopeFor(gym.Id)))
        {
            db.Services.Add(service);
            db.Sessions.Add(session);
            db.CheckIns.Add(checkIn);
            db.Bookings.Add(new Booking { Id = Guid.NewGuid(), WorkspaceId = gym.Id, SessionId = session.Id, MemberUserId = member.Id, CheckInId = checkIn.Id });
            await db.SaveChangesAsync();
        }

        await using var bad = Db(ScopeFor(gym.Id));
        bad.Bookings.Add(new Booking
        {
            Id = Guid.NewGuid(), WorkspaceId = gym.Id, SessionId = session.Id, MemberUserId = member.Id,
            Status = BookingStatus.Withdrawn, CheckInId = Guid.NewGuid(),
        });
        await Assert.ThrowsAsync<DbUpdateException>(() => bad.SaveChangesAsync());
    }

    /// <summary>The idempotency key is unique across the ledger, so a retry cannot pay twice.</summary>
    [Fact]
    public async Task Ledger_idempotency_key_is_unique()
    {
        var (gym, member) = await SeedGymAndMemberAsync();
        var key = $"checkin:{Guid.NewGuid()}";
        await using (var db = Db(ScopeFor(gym.Id)))
        {
            db.PointTransactions.Add(NewTransaction(gym.Id, member.Id, 10, key));
            await db.SaveChangesAsync();
        }

        await using var again = Db(ScopeFor(gym.Id));
        again.PointTransactions.Add(NewTransaction(gym.Id, member.Id, 10, key));
        await Assert.ThrowsAsync<DbUpdateException>(() => again.SaveChangesAsync());
    }

    /// <summary>A capped row keeps what was given and what the cap cut; a double window keeps its multiplier; points may be zero.</summary>
    [Fact]
    public async Task Ledger_keeps_the_original_points_and_multiplier()
    {
        var (gym, member) = await SeedGymAndMemberAsync();
        var capped = NewTransaction(gym.Id, member.Id, 0);
        capped.OriginalPoints = 40;
        var doubled = NewTransaction(gym.Id, member.Id, 20);
        doubled.Multiplier = 2m;
        await using (var db = Db(ScopeFor(gym.Id)))
        {
            db.PointTransactions.AddRange(capped, doubled);
            await db.SaveChangesAsync();
        }

        await using var read = Db(ScopeFor(gym.Id));
        Assert.Equal(40, (await read.PointTransactions.SingleAsync(t => t.Id == capped.Id)).OriginalPoints);
        Assert.Equal(2m, (await read.PointTransactions.SingleAsync(t => t.Id == doubled.Id)).Multiplier);
    }

    /// <summary>The balance can never go below zero: the database refuses it.</summary>
    [Fact]
    public async Task Member_points_balance_cannot_be_negative()
    {
        var (gym, member) = await SeedGymAndMemberAsync();
        await using var db = Db(ScopeFor(gym.Id));
        db.MemberPoints.Add(new MemberPoints { WorkspaceId = gym.Id, UserId = member.Id, Balance = -1 });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    /// <summary>A member has one points row per gym, and a gym has one rule per code.</summary>
    [Fact]
    public async Task Member_points_and_rule_codes_are_unique_per_gym()
    {
        var (gymA, memberA) = await SeedGymAndMemberAsync();
        var (gymB, _) = await SeedGymAndMemberAsync();
        await using (var db = Db(ScopeFor(gymA.Id)))
        {
            db.MemberPoints.Add(new MemberPoints { WorkspaceId = gymA.Id, UserId = memberA.Id });
            db.PointRules.Add(new PointRule { Id = Guid.NewGuid(), WorkspaceId = gymA.Id, Code = PointRuleCodes.BuddyDay, Points = 20 });
            await db.SaveChangesAsync();
        }
        await using (var db = Db(ScopeFor(gymB.Id)))
        {
            db.PointRules.Add(new PointRule { Id = Guid.NewGuid(), WorkspaceId = gymB.Id, Code = PointRuleCodes.BuddyDay, Points = 30 });
            await db.SaveChangesAsync();
        }

        await using var duplicate = Db(ScopeFor(gymA.Id));
        duplicate.PointRules.Add(new PointRule { Id = Guid.NewGuid(), WorkspaceId = gymA.Id, Code = PointRuleCodes.BuddyDay, Points = 5 });
        await Assert.ThrowsAsync<DbUpdateException>(() => duplicate.SaveChangesAsync());
    }

    /// <summary>A double-points window must end after it starts.</summary>
    [Fact]
    public async Task Double_points_window_must_end_after_it_starts()
    {
        var (gym, _) = await SeedGymAndMemberAsync();
        var now = DateTimeOffset.UtcNow;
        await using var db = Db(ScopeFor(gym.Id));
        db.DoublePointsWindows.Add(new DoublePointsWindow { Id = Guid.NewGuid(), WorkspaceId = gym.Id, Name = "Bad", StartsAt = now, EndsAt = now.AddHours(-1) });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    /// <summary>A badge is awarded to a member once per gym, and only a real global badge can be awarded.</summary>
    [Fact]
    public async Task User_badge_is_awarded_once_and_needs_a_real_badge()
    {
        var (gym, member) = await SeedGymAndMemberAsync();
        var badgeId = PointsCatalog.Badges[0].Id;
        await using (var db = Db(ScopeFor(gym.Id)))
        {
            db.UserBadges.Add(new UserBadge { Id = Guid.NewGuid(), WorkspaceId = gym.Id, UserId = member.Id, BadgeId = badgeId, AwardedAt = DateTimeOffset.UtcNow });
            await db.SaveChangesAsync();
        }

        await using var again = Db(ScopeFor(gym.Id));
        again.UserBadges.Add(new UserBadge { Id = Guid.NewGuid(), WorkspaceId = gym.Id, UserId = member.Id, BadgeId = badgeId, AwardedAt = DateTimeOffset.UtcNow });
        await Assert.ThrowsAsync<DbUpdateException>(() => again.SaveChangesAsync());

        await using var unknown = Db(ScopeFor(gym.Id));
        unknown.UserBadges.Add(new UserBadge { Id = Guid.NewGuid(), WorkspaceId = gym.Id, UserId = member.Id, BadgeId = Guid.NewGuid(), AwardedAt = DateTimeOffset.UtcNow });
        await Assert.ThrowsAsync<DbUpdateException>(() => unknown.SaveChangesAsync());
    }

    /// <summary>A month is closed once per gym, ranks start at 1, and a member appears once in a snapshot.</summary>
    [Fact]
    public async Task Leaderboard_snapshot_rules_hold()
    {
        var (gym, member) = await SeedGymAndMemberAsync();
        var snapshot = new LeaderboardSnapshot
        {
            Id = Guid.NewGuid(), WorkspaceId = gym.Id, PeriodStart = new DateOnly(2026, 11, 1), PeriodEnd = new DateOnly(2026, 11, 30), ClosedAt = DateTimeOffset.UtcNow,
            Entries = [new LeaderboardEntry { Id = Guid.NewGuid(), WorkspaceId = gym.Id, UserId = member.Id, Rank = 1, Points = 120 }],
        };
        await using (var db = Db(ScopeFor(gym.Id)))
        {
            db.LeaderboardSnapshots.Add(snapshot);
            await db.SaveChangesAsync();
        }

        await using var sameMonth = Db(ScopeFor(gym.Id));
        sameMonth.LeaderboardSnapshots.Add(new LeaderboardSnapshot
        {
            Id = Guid.NewGuid(), WorkspaceId = gym.Id, PeriodStart = new DateOnly(2026, 11, 1), PeriodEnd = new DateOnly(2026, 11, 30), ClosedAt = DateTimeOffset.UtcNow,
        });
        await Assert.ThrowsAsync<DbUpdateException>(() => sameMonth.SaveChangesAsync());

        await using var twice = Db(ScopeFor(gym.Id));
        twice.LeaderboardEntries.Add(new LeaderboardEntry { Id = Guid.NewGuid(), WorkspaceId = gym.Id, SnapshotId = snapshot.Id, UserId = member.Id, Rank = 2, Points = 5 });
        await Assert.ThrowsAsync<DbUpdateException>(() => twice.SaveChangesAsync());

        await using var rankZero = Db(ScopeFor(gym.Id));
        var other = new User { Id = Guid.NewGuid(), Email = $"p-{Uid()}@test.local", PasswordHash = "x", IsActive = true };
        await using (var seed = SeedDb())
        {
            seed.Users.Add(other);
            await seed.SaveChangesAsync();
        }
        rankZero.LeaderboardEntries.Add(new LeaderboardEntry { Id = Guid.NewGuid(), WorkspaceId = gym.Id, SnapshotId = snapshot.Id, UserId = other.Id, Rank = 0, Points = 5 });
        await Assert.ThrowsAsync<DbUpdateException>(() => rankZero.SaveChangesAsync());
    }

    /// <summary>The gym filter hides another gym's check-ins, ledger, points and leaderboards.</summary>
    [Fact]
    public async Task Another_gyms_rows_are_hidden()
    {
        var (gymA, member) = await SeedGymAndMemberAsync();
        var (gymB, _) = await SeedGymAndMemberAsync();
        await using (var db = Db(ScopeFor(gymA.Id)))
        {
            db.CheckIns.Add(NewCheckIn(gymA.Id, member.Id, new DateOnly(2026, 12, 23)));
            db.PointTransactions.Add(NewTransaction(gymA.Id, member.Id, 10));
            db.MemberPoints.Add(new MemberPoints { WorkspaceId = gymA.Id, UserId = member.Id });
            db.PointRules.Add(new PointRule { Id = Guid.NewGuid(), WorkspaceId = gymA.Id, Code = PointRuleCodes.CheckIn, Points = 10 });
            await db.SaveChangesAsync();
        }

        await using var other = Db(ScopeFor(gymB.Id));
        Assert.False(await other.CheckIns.AnyAsync());
        Assert.False(await other.PointTransactions.AnyAsync());
        Assert.False(await other.MemberPoints.AnyAsync());
        Assert.False(await other.PointRules.AnyAsync());
    }
}
