using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces;
using Core.Infrastructure.Caching;
using Core.Application.Features.Points.Contracts;
using Core.Application.Features.Points.Queries.GetLeaderboard;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using LeaderboardPeriod = Core.Application.Features.Points.Contracts.LeaderboardPeriod;
using PointReason = Core.Domain.Points.PointReason;
using Core.Domain.Points;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// M4.8-B: the leaderboards. Equal points share a rank, staff, former and opted-out members are never listed, the month
/// is the gym-local month and counts earned points only, and every number stays inside the caller's gym.
/// </summary>
[Collection("Integration")]
public sealed class LeaderboardTests(PgContainerFixture pg, RedisFixture redis) : IntegrationTestBase(pg), IClassFixture<RedisFixture>
{
    private async Task<Guid> SeedGymAsync(string zone = "Asia/Beirut")
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"lb-{Uid()}", TimeZone = zone, Kind = WorkspaceKind.Managed };
        await using var db = SeedDb();
        db.Workspaces.Add(gym);
        await db.SaveChangesAsync();
        return gym.Id;
    }

    private async Task<User> SeedMemberAsync(
        Guid gymId, string firstName, int lifetime, Guid? roleId = null, bool optedOut = false, MembershipStatus status = MembershipStatus.Active)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"lb-{Uid()}@test.local", PasswordHash = "x", IsActive = true, FirstName = firstName, LastName = "Test",
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
        var membership = new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = id, WorkspaceId = gymId, RoleId = roleId ?? GymRoles.MemberId, Status = status,
            IsActive = status == MembershipStatus.Active,
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(membership);
        if (optedOut)
            db.MemberProfiles.Add(new MemberProfile { WorkspaceMembershipId = membership.Id, WorkspaceId = gymId, ShowOnLeaderboard = false });
        db.MemberPoints.Add(new MemberPoints { WorkspaceId = gymId, UserId = id, Balance = lifetime, LifetimePoints = lifetime, LevelNumber = 1 });
        await db.SaveChangesAsync();
        return user;
    }

    private async Task EarnAsync(Guid gymId, User user, int points, DateTimeOffset at, PointReason reason = PointReason.Rule)
    {
        await using var db = SeedDb();
        db.PointTransactions.Add(new PointTransaction
        {
            Id = Guid.NewGuid(), WorkspaceId = gymId, UserId = user.Id, Points = points, Reason = reason, OccurredAt = at,
            IdempotencyKey = Guid.NewGuid().ToString(),
        });
        await db.SaveChangesAsync();
    }

    private async Task<LeaderboardDto> ReadAsync(Guid gymId, User caller, LeaderboardPeriod period)
    {
        await using var ctx = As(caller.Id, caller.Email!, workspaceId: gymId);
        var result = await ctx.Sender.Send(new GetLeaderboardQuery(period));
        Assert.True(result.IsSuccess, result.IsSuccess ? null : result.Error.Code);
        return result.Value!;
    }

    /// <summary>All time: highest first, equal points share a rank and the next one skips (1, 1, 3); staff, former and opted-out members never show; my own row follows the same rank.</summary>
    [Fact]
    public async Task All_time_shares_ties_and_hides_staff_former_and_opted_out()
    {
        var gym = await SeedGymAsync();
        var other = await SeedGymAsync();
        var ana = await SeedMemberAsync(gym, "Ana", 900);
        var bob = await SeedMemberAsync(gym, "Bob", 900);
        var cy = await SeedMemberAsync(gym, "Cy", 500);
        var zero = await SeedMemberAsync(gym, "Zed", 0);
        await SeedMemberAsync(gym, "Coach", 5000, roleId: GymRoles.CoachId);
        await SeedMemberAsync(gym, "Former", 4000, status: MembershipStatus.Left);
        var hider = await SeedMemberAsync(gym, "Hider", 3000, optedOut: true);
        await SeedMemberAsync(other, "Elsewhere", 7000);

        var board = await ReadAsync(gym, cy, LeaderboardPeriod.All);

        Assert.Null(board.PeriodStart);
        Assert.Null(board.PeriodEnd);
        Assert.Equal([1, 1, 3], board.Entries.Select(e => e.Rank));
        Assert.Equal([900, 900, 500], board.Entries.Select(e => e.Points));
        Assert.Equal(new[] { ana.Id, bob.Id }.Order(), board.Entries.Take(2).Select(e => e.UserId).Order());
        Assert.Equal("Rookie", board.Entries[2].LevelName);
        Assert.Equal(new LeaderboardMeDto(3, 500, false), board.Me);
        Assert.DoesNotContain(board.Entries, e => e.UserId == zero.Id || e.UserId == hider.Id);

        // The opted-out member still sees their own points but no rank.
        var hidden = await ReadAsync(gym, hider, LeaderboardPeriod.All);
        Assert.Equal(new LeaderboardMeDto(null, 3000, true), hidden.Me);
    }

    /// <summary>The board holds 10 rows, and a caller below them still gets their own rank.</summary>
    [Fact]
    public async Task Top_ten_only_and_me_outside_it()
    {
        var gym = await SeedGymAsync();
        for (var i = 0; i < 12; i++)
            await SeedMemberAsync(gym, $"M{i}", 1000 - i * 10);
        var last = await SeedMemberAsync(gym, "Last", 5);

        var board = await ReadAsync(gym, last, LeaderboardPeriod.All);

        Assert.Equal(10, board.Entries.Count);
        Assert.Equal(1000, board.Entries[0].Points);
        Assert.Equal(new LeaderboardMeDto(13, 5, false), board.Me);
    }

    /// <summary>The month is the gym-local month: a row one minute before local midnight on the 1st belongs to the previous month, one at midnight to this one; only earned points count, not spends or refunds.</summary>
    [Fact]
    public async Task Month_uses_the_gym_local_month_and_counts_earned_points_only()
    {
        var gym = await SeedGymAsync();
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Beirut");
        var today = GymTime.Today(DateTimeOffset.UtcNow, zone);
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        var startUtc = GymTime.LocalDayRangeUtc(monthStart, zone).StartUtc;

        var ana = await SeedMemberAsync(gym, "Ana", 0);
        var bob = await SeedMemberAsync(gym, "Bob", 0);
        await EarnAsync(gym, ana, 100, startUtc);
        await EarnAsync(gym, ana, 40, startUtc.AddDays(1).AddMinutes(-1));
        await EarnAsync(gym, ana, 999, startUtc.AddMinutes(-1)); // last month, gym time
        await EarnAsync(gym, ana, -50, startUtc.AddHours(2), PointReason.ShopSpend);
        await EarnAsync(gym, ana, 50, startUtc.AddHours(3), PointReason.ShopRefund);
        await EarnAsync(gym, bob, 140, startUtc.AddHours(5));

        var board = await ReadAsync(gym, ana, LeaderboardPeriod.Month);

        Assert.Equal(monthStart, board.PeriodStart);
        Assert.Equal(monthStart.AddMonths(1).AddDays(-1), board.PeriodEnd);
        Assert.Equal([1, 1], board.Entries.Select(e => e.Rank));
        Assert.All(board.Entries, e => Assert.Equal(140, e.Points));
        Assert.Equal(new LeaderboardMeDto(1, 140, false), board.Me);
    }

    /// <summary>Staff points never reach the monthly board, and a gym with no points answers an empty board with no rank for the caller.</summary>
    [Fact]
    public async Task Month_hides_staff_and_an_empty_gym_is_an_empty_board()
    {
        var gym = await SeedGymAsync();
        var coach = await SeedMemberAsync(gym, "Coach", 0, roleId: GymRoles.CoachId);
        var member = await SeedMemberAsync(gym, "Mia", 0);
        await EarnAsync(gym, coach, 500, DateTimeOffset.UtcNow);

        var board = await ReadAsync(gym, member, LeaderboardPeriod.Month);

        Assert.Empty(board.Entries);
        Assert.Equal(new LeaderboardMeDto(null, 0, false), board.Me);
        Assert.Equal(new LeaderboardMeDto(null, 500, true), (await ReadAsync(gym, coach, LeaderboardPeriod.Month)).Me);
    }

    /// <summary>A deleted or deactivated account keeps an Active membership, but never shows on the board (name and photo included), and the people below move up.</summary>
    [Fact]
    public async Task Deleted_and_deactivated_accounts_are_not_ranked()
    {
        var gym = await SeedGymAsync();
        var ana = await SeedMemberAsync(gym, "Ana", 900);
        var gone = await SeedMemberAsync(gym, "Gone", 800);
        var off = await SeedMemberAsync(gym, "Off", 700);
        var cy = await SeedMemberAsync(gym, "Cy", 500);
        await using (var db = SeedDb())
        {
            await db.Users.Where(u => u.Id == gone.Id).ExecuteUpdateAsync(u => u.SetProperty(x => x.IsDeleted, true));
            await db.Users.Where(u => u.Id == off.Id).ExecuteUpdateAsync(u => u.SetProperty(x => x.IsActive, false));
        }

        var all = await ReadAsync(gym, cy, LeaderboardPeriod.All);

        Assert.Equal([ana.Id, cy.Id], all.Entries.Select(e => e.UserId));
        Assert.Equal(new LeaderboardMeDto(2, 500, false), all.Me);
    }

    /// <summary>With a real Redis: the second read of the top 10 comes from the cache (a row added behind its back is not seen), and an earn through the ledger clears it at once.</summary>
    [Fact]
    public async Task Cached_top_ten_is_cleared_by_an_earn()
    {
        using var cache = new RedisAuthCache(
            Options.Create(new RedisCacheOptions { ConnectionString = redis.ConnectionString, KeyPrefix = Uid(), TtlSeconds = 60 }),
            NullLogger<RedisAuthCache>.Instance);
        AuthCacheOverride = cache;
        var gym = await SeedGymAsync();
        await SeedMemberAsync(gym, "Ana", 900);
        var cy = await SeedMemberAsync(gym, "Cy", 500);

        Assert.Equal(2, (await ReadAsync(gym, cy, LeaderboardPeriod.All)).Entries.Count);

        await SeedMemberAsync(gym, "Dee", 700); // written straight to the database: only a cleared cache can show it
        Assert.Equal(2, (await ReadAsync(gym, cy, LeaderboardPeriod.All)).Entries.Count);

        await using (var ctx = As(cy.Id, cy.Email!, workspaceId: gym))
        {
            var earned = await ctx.Get<IPointsLedger>().EarnAsync(new PointsEarnRequest(
                gym, cy.Id, 5, PointReason.StaffAward, Guid.NewGuid().ToString(), DateTimeOffset.UtcNow, new DateOnly(2026, 12, 27), CountsTowardCap: false));
            Assert.True(earned.IsSuccess);
        }

        Assert.Equal(3, (await ReadAsync(gym, cy, LeaderboardPeriod.All)).Entries.Count);
    }
}
