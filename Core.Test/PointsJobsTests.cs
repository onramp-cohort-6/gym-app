using Microsoft.EntityFrameworkCore;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Points.Jobs;
using Core.Domain.CheckIns;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Domain.Points;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// M4.10-B: the points jobs. The weekly streak rule (0 resets, 1-2 keep, 3+ adds 1, never twice for a week, caught up after a
/// missed run), comeback points after 14 days away, the monthly leaderboard close and the nightly ledger-sum check. Every job
/// is rerun to prove it adds nothing the second time.
/// </summary>
[Collection("Integration")]
public sealed class PointsJobsTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private static readonly TimeZoneInfo Beirut = GymTime.ResolveZone("Asia/Beirut").Value!;

    private static DateOnly Today => GymTime.Today(DateTimeOffset.UtcNow, Beirut);

    /// <summary>Monday of the newest week that is completely over, in the gym's time zone.</summary>
    private static DateOnly LastWeek => GymTime.StartOfWeek(Today).AddDays(-7);

    private async Task<Workspace> SeedGymAsync(int? comebackPoints = 50, int? streak3Points = null)
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"pj-{Uid()}", TimeZone = "Asia/Beirut", Kind = WorkspaceKind.Managed };
        await using var db = SeedDb();
        db.Workspaces.Add(gym);
        await db.SaveChangesAsync();
        db.PointRules.Add(new PointRule { Id = Guid.NewGuid(), WorkspaceId = gym.Id, Code = PointRuleCodes.Comeback14, Points = comebackPoints ?? 0, IsEnabled = comebackPoints is not null });
        db.PointRules.Add(new PointRule { Id = Guid.NewGuid(), WorkspaceId = gym.Id, Code = PointRuleCodes.Streak3, Points = streak3Points ?? 0, IsEnabled = streak3Points is not null });
        await db.SaveChangesAsync();
        await db.Database.ExecuteSqlRawAsync(
            "INSERT INTO \"GymSettings\" (\"WorkspaceId\", \"JoinCode\", \"CheckInQrToken\", \"CheckInRadiusMeters\", \"JoinCodeActive\", \"JoinRequiresApproval\", \"DeclineWaitDays\", \"PartnerRequestExpiryDays\", \"DailyPointCap\") " +
            "VALUES ({0}, {1}, {2}, 150, true, true, 14, 7, 300)", gym.Id, Uid(), Uid());
        return gym;
    }

    private async Task<User> SeedMemberAsync(Workspace gym, Guid? roleId = null, bool active = true, bool showOnLeaderboard = true,
        int streakWeeks = 0, int best = 0, DateOnly? streakWeekStart = null)
    {
        var id = Guid.NewGuid();
        var member = new User { Id = id, Email = $"pj-{Uid()}@test.local", PasswordHash = "x", IsActive = true,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id } };
        var membershipId = Guid.NewGuid();
        await using var db = SeedDb();
        db.Users.Add(member);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = membershipId, UserId = id, WorkspaceId = gym.Id, RoleId = roleId ?? GymRoles.MemberId, IsActive = active,
            Status = active ? MembershipStatus.Active : MembershipStatus.Left, JoinedAt = DateTimeOffset.UtcNow,
        });
        db.MemberPoints.Add(new MemberPoints { WorkspaceId = gym.Id, UserId = id, StreakWeeks = streakWeeks, BestStreakWeeks = best, StreakWeekStart = streakWeekStart });
        await db.SaveChangesAsync();
        if (!showOnLeaderboard)
        {
            db.MemberProfiles.Add(new MemberProfile { WorkspaceMembershipId = membershipId, WorkspaceId = gym.Id, ShowOnLeaderboard = false });
            await db.SaveChangesAsync();
        }

        return member;
    }

    private async Task<Guid> AddCheckInAsync(Workspace gym, User member, DateOnly day, CheckInStatus status = CheckInStatus.Accepted)
    {
        var id = Guid.NewGuid();
        await using var db = SeedDb();
        db.CheckIns.Add(new CheckIn
        {
            Id = id, WorkspaceId = gym.Id, UserId = member.Id, LocalDate = day, Status = status,
            RefusalReason = status == CheckInStatus.Refused ? CheckInRefusalReason.TooFar : null,
            CheckedInAt = GymTime.ToUtcLenient(day, new TimeOnly(18, 0), Beirut),
        });
        await db.SaveChangesAsync();
        return id;
    }

    private async Task<MemberPoints> PointsOfAsync(Workspace gym, User member)
    {
        await using var db = SeedDb();
        return await db.MemberPoints.IgnoreQueryFilters().AsNoTracking().SingleAsync(m => m.WorkspaceId == gym.Id && m.UserId == member.Id);
    }

    private async Task<int> RunAsync<T>(T command) where T : MediatR.IRequest<Core.Application.Common.Result<int>>
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(command);
        Assert.True(result.IsSuccess, result.IsSuccess ? null : result.Error.Message);
        return result.Value;
    }

    /// <summary>The rule on its own: no visit resets, 1 or 2 keep, 3 or more add 1, and the best streak never goes down.</summary>
    [Theory]
    [InlineData(4, 6, 0, 0, 6)]
    [InlineData(4, 6, 1, 4, 6)]
    [InlineData(4, 6, 2, 4, 6)]
    [InlineData(4, 6, 3, 5, 6)]
    [InlineData(6, 6, 7, 7, 7)]
    public void Streak_rule_follows_the_decided_table(int streak, int best, int visits, int expectedStreak, int expectedBest) =>
        Assert.Equal((expectedStreak, expectedBest), StreakRules.Apply(streak, best, visits));

    /// <summary>
    /// A finished week with 3 visits adds 1 and updates the best; 0 visits resets; 1-2 keep; a refused attempt is no visit. A rerun
    /// counts nothing twice, and the week of a member who missed earlier runs is caught up week by week.
    /// </summary>
    [Fact]
    public async Task Weekly_streak_counts_each_finished_week_once()
    {
        var gym = await SeedGymAsync();
        // A streak is only ever written by this job, so a member with one has been counted up to the week before.
        var before = LastWeek.AddDays(-7);
        var added = await SeedMemberAsync(gym, streakWeeks: 2, best: 2, streakWeekStart: before);
        var reset = await SeedMemberAsync(gym, streakWeeks: 5, best: 5, streakWeekStart: before);
        var kept = await SeedMemberAsync(gym, streakWeeks: 3, best: 4, streakWeekStart: before);
        var fresh = await SeedMemberAsync(gym);
        var caughtUp = await SeedMemberAsync(gym, streakWeeks: 1, best: 1, streakWeekStart: LastWeek.AddDays(-14));
        foreach (var day in new[] { 0, 2, 4 }) await AddCheckInAsync(gym, added, LastWeek.AddDays(day));
        await AddCheckInAsync(gym, added, LastWeek.AddDays(5), CheckInStatus.Refused);
        foreach (var day in new[] { 1, 3 }) await AddCheckInAsync(gym, kept, LastWeek.AddDays(day));
        foreach (var day in new[] { 0, 1, 2 }) await AddCheckInAsync(gym, fresh, LastWeek.AddDays(day));
        foreach (var week in new[] { LastWeek.AddDays(-7), LastWeek })
            foreach (var day in new[] { 0, 1, 2 }) await AddCheckInAsync(gym, caughtUp, week.AddDays(day));

        await RunAsync(new RunPointsWeeklyStreakCommand());

        Assert.Equal((3, 3, LastWeek), Brief(await PointsOfAsync(gym, added)));
        Assert.Equal((0, 5, LastWeek), Brief(await PointsOfAsync(gym, reset)));
        Assert.Equal((3, 4, LastWeek), Brief(await PointsOfAsync(gym, kept)));
        Assert.Equal((3, 3, LastWeek), Brief(await PointsOfAsync(gym, caughtUp)));
        Assert.Equal((1, 1, LastWeek), Brief(await PointsOfAsync(gym, fresh)));

        await RunAsync(new RunPointsWeeklyStreakCommand());

        Assert.Equal((3, 3, LastWeek), Brief(await PointsOfAsync(gym, added)));
        Assert.Equal((3, 3, LastWeek), Brief(await PointsOfAsync(gym, caughtUp)));
    }

    private static (int Streak, int Best, DateOnly? Week) Brief(MemberPoints p) => (p.StreakWeeks, p.BestStreakWeeks, p.StreakWeekStart);

    /// <summary>A week that counts pays the Streak3 rule once, even when the job runs again; a gym that gives 0 points for it pays nothing.</summary>
    [Fact]
    public async Task Weekly_streak_pays_the_streak3_rule_once()
    {
        var paying = await SeedGymAsync(streak3Points: 20);
        var free = await SeedGymAsync();
        var a = await SeedMemberAsync(paying);
        var b = await SeedMemberAsync(free);
        foreach (var day in new[] { 0, 1, 2 }) { await AddCheckInAsync(paying, a, LastWeek.AddDays(day)); await AddCheckInAsync(free, b, LastWeek.AddDays(day)); }

        await RunAsync(new RunPointsWeeklyStreakCommand());
        await RunAsync(new RunPointsWeeklyStreakCommand());

        await using var db = SeedDb();
        var rows = await db.PointTransactions.IgnoreQueryFilters().Where(t => t.WorkspaceId == paying.Id || t.WorkspaceId == free.Id).ToListAsync();
        var row = Assert.Single(rows);
        Assert.Equal((paying.Id, a.Id, 20, PointReason.Rule), (row.WorkspaceId, row.UserId, row.Points, row.Reason));
        Assert.Equal(20, (await PointsOfAsync(paying, a)).Balance);
    }

    /// <summary>A check-in after 14 or more days away pays the Comeback14 rule once; a first check-in, a shorter break, a gap of 13 days, a member who left and a gym with the rule off pay nothing.</summary>
    [Fact]
    public async Task Comeback_points_are_paid_once_after_fourteen_days()
    {
        var gym = await SeedGymAsync(comebackPoints: 50);
        var returned = await SeedMemberAsync(gym);
        var first = await SeedMemberAsync(gym);
        var short13 = await SeedMemberAsync(gym);
        var left = await SeedMemberAsync(gym, active: false);
        await AddCheckInAsync(gym, returned, Today.AddDays(-20));
        var back = await AddCheckInAsync(gym, returned, Today.AddDays(-5));
        await AddCheckInAsync(gym, first, Today.AddDays(-5));
        await AddCheckInAsync(gym, short13, Today.AddDays(-18));
        await AddCheckInAsync(gym, short13, Today.AddDays(-5));
        await AddCheckInAsync(gym, left, Today.AddDays(-20));
        await AddCheckInAsync(gym, left, Today.AddDays(-5));
        var off = await SeedGymAsync(comebackPoints: null);
        var offMember = await SeedMemberAsync(off);
        await AddCheckInAsync(off, offMember, Today.AddDays(-20));
        await AddCheckInAsync(off, offMember, Today.AddDays(-5));

        await RunAsync(new RunPointsComebackCommand());
        var again = await RunAsync(new RunPointsComebackCommand());

        Assert.Equal(0, again);
        await using var db = SeedDb();
        var rows = await db.PointTransactions.IgnoreQueryFilters().Where(t => t.WorkspaceId == gym.Id || t.WorkspaceId == off.Id).ToListAsync();
        var row = Assert.Single(rows);
        Assert.Equal((returned.Id, 50, back, RunPointsComebackCommandHandler.Key(back)), (row.UserId, row.Points, row.SourceId, row.IdempotencyKey));
        Assert.Equal(50, (await PointsOfAsync(gym, returned)).Balance);
    }

    /// <summary>
    /// The finished month is stored once: members only (not staff, not people who hid themselves or left), earned points only (no
    /// shop refund, nothing from the current month), equal points share a rank (1, 1, 3), and a rerun stores nothing more.
    /// </summary>
    [Fact]
    public async Task Monthly_close_stores_the_ranking_once()
    {
        var gym = await SeedGymAsync();
        var a = await SeedMemberAsync(gym);
        var b = await SeedMemberAsync(gym);
        var c = await SeedMemberAsync(gym);
        var staff = await SeedMemberAsync(gym, roleId: GymRoles.CoachId);
        var hidden = await SeedMemberAsync(gym, showOnLeaderboard: false);
        var left = await SeedMemberAsync(gym, active: false);
        var firstOfThisMonth = new DateOnly(Today.Year, Today.Month, 1);
        var lastMonth = firstOfThisMonth.AddMonths(-1);
        var inLastMonth = GymTime.ToUtcLenient(lastMonth.AddDays(9), new TimeOnly(12, 0), Beirut);
        var inThisMonth = GymTime.ToUtcLenient(firstOfThisMonth, new TimeOnly(12, 0), Beirut);
        await using (var db = SeedDb())
        {
            void Row(User u, int points, DateTimeOffset at, PointReason reason = PointReason.Rule) => db.PointTransactions.Add(new PointTransaction
            {
                Id = Guid.NewGuid(), WorkspaceId = gym.Id, UserId = u.Id, Points = points, Reason = reason, OccurredAt = at, IdempotencyKey = Guid.NewGuid().ToString(),
            });
            Row(a, 100, inLastMonth); Row(b, 60, inLastMonth); Row(b, 40, inLastMonth.AddDays(1)); Row(c, 50, inLastMonth);
            Row(c, 500, inLastMonth, PointReason.ShopRefund); Row(a, 900, inThisMonth);
            Row(staff, 999, inLastMonth); Row(hidden, 999, inLastMonth); Row(left, 999, inLastMonth);
            await db.SaveChangesAsync();
        }

        await RunAsync(new RunPointsMonthlyCloseCommand());
        await RunAsync(new RunPointsMonthlyCloseCommand());

        await using var check = SeedDb();
        var snapshot = await check.LeaderboardSnapshots.IgnoreQueryFilters().Include(s => s.Entries).SingleAsync(s => s.WorkspaceId == gym.Id);
        Assert.Equal((LeaderboardPeriod.Month, lastMonth, firstOfThisMonth.AddDays(-1)), (snapshot.Period, snapshot.PeriodStart, snapshot.PeriodEnd));
        var ranked = snapshot.Entries.OrderBy(e => e.Rank).ThenBy(e => e.UserId).Select(e => (e.Rank, e.Points)).ToList();
        Assert.Equal([(1, 100), (1, 100), (3, 50)], ranked);
        Assert.Equal(new[] { a.Id, b.Id, c.Id }.Order(), snapshot.Entries.Select(e => e.UserId).Order());
    }

    /// <summary>A member whose stored balance differs from the ledger sum is reported with both numbers (a balance that matches is not), and the run fails so the Jobs page shows it.</summary>
    [Fact]
    public async Task Ledger_check_reports_a_balance_that_differs_from_the_ledger()
    {
        var gym = await SeedGymAsync();
        var fine = await SeedMemberAsync(gym);
        var broken = await SeedMemberAsync(gym);
        await using (var db = SeedDb())
        {
            db.PointTransactions.Add(new PointTransaction { Id = Guid.NewGuid(), WorkspaceId = gym.Id, UserId = fine.Id, Points = 80, Reason = PointReason.Rule, OccurredAt = DateTimeOffset.UtcNow, IdempotencyKey = Guid.NewGuid().ToString() });
            db.PointTransactions.Add(new PointTransaction { Id = Guid.NewGuid(), WorkspaceId = gym.Id, UserId = broken.Id, Points = 50, Reason = PointReason.Rule, OccurredAt = DateTimeOffset.UtcNow, IdempotencyKey = Guid.NewGuid().ToString() });
            await db.SaveChangesAsync();
            await db.MemberPoints.IgnoreQueryFilters().Where(m => m.WorkspaceId == gym.Id && m.UserId == fine.Id).ExecuteUpdateAsync(s => s.SetProperty(m => m.Balance, 80).SetProperty(m => m.LifetimePoints, 80));
            await db.MemberPoints.IgnoreQueryFilters().Where(m => m.WorkspaceId == gym.Id && m.UserId == broken.Id).ExecuteUpdateAsync(s => s.SetProperty(m => m.Balance, 70));
        }

        await using var ctx = AsAnon();
        var (rows, total) = await ctx.Get<IPointsJobRepository>().ListLedgerMismatchesAsync(10_000);
        var run = await ctx.Sender.Send(new RunPointsLedgerCheckCommand());

        var mine = rows.Where(r => r.WorkspaceId == gym.Id).ToList();
        Assert.Equal(new LedgerMismatch(gym.Id, broken.Id, 70, 50), Assert.Single(mine));
        Assert.True(total >= 1);
        Assert.False(run.IsSuccess);
        Assert.Equal("Points.LedgerMismatch", run.Error.Code);
    }
}
