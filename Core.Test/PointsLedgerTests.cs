using Microsoft.EntityFrameworkCore;
using Core.Application.Common.Interfaces;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Domain.Points;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// M4.5-B: the points ledger. The balance always equals the sum of the ledger rows, the daily cap and the
/// double-points windows are applied once (also for parallel awards), a repeated idempotency key pays nothing,
/// and a spend can never take the balance below 0.
/// </summary>
[Collection("Integration")]
public sealed class PointsLedgerTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private static readonly DateOnly Today = new(2026, 12, 23);

    private async Task<(Workspace Gym, User Member)> SeedAsync(int? cap = null)
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"pl-{Uid()}", TimeZone = "Asia/Beirut" };
        var member = new User { Id = Guid.NewGuid(), Email = $"pl-{Uid()}@test.local", PasswordHash = "x", IsActive = true };
        await using var db = SeedDb();
        db.Workspaces.Add(gym);
        db.Users.Add(member);
        // Raw rows keep the test independent of the session gym (the ledger service works for jobs too).
        await db.SaveChangesAsync();
        await db.Database.ExecuteSqlRawAsync(
            "INSERT INTO \"GymSettings\" (\"WorkspaceId\", \"JoinCode\", \"CheckInQrToken\", \"CheckInRadiusMeters\", \"JoinCodeActive\", \"JoinRequiresApproval\", \"DeclineWaitDays\", \"PartnerRequestExpiryDays\", \"DailyPointCap\") " +
            "VALUES ({0}, {1}, {2}, 150, true, true, 14, 7, {3})", gym.Id, Uid()[..8], Uid(), cap ?? 300);
        return (gym, member);
    }

    private PointsEarnRequest Earn(Workspace gym, User member, int points, string? key = null, bool capped = true, DateOnly? day = null,
        PointReason reason = PointReason.Rule, DateTimeOffset? at = null, bool doubled = false)
        => new(gym.Id, member.Id, points, reason, key ?? Guid.NewGuid().ToString(), at ?? DateTimeOffset.UtcNow, day ?? Today, CountsTowardCap: capped, AppliesDoubleWindow: doubled);

    private async Task<(int Balance, int Lifetime, int Level, int Sum)> StateAsync(Workspace gym, User member)
    {
        await using var db = SeedDb();
        var summary = await db.MemberPoints.IgnoreQueryFilters().SingleAsync(m => m.WorkspaceId == gym.Id && m.UserId == member.Id);
        var sum = await db.PointTransactions.IgnoreQueryFilters().Where(t => t.WorkspaceId == gym.Id && t.UserId == member.Id).SumAsync(t => t.Points);
        return (summary.Balance, summary.LifetimePoints, summary.LevelNumber, sum);
    }

    /// <summary>An award adds a ledger row and the balance, lifetime points and level follow it; the balance is always the ledger sum.</summary>
    [Fact]
    public async Task Earn_adds_a_row_and_the_balance_matches_the_ledger()
    {
        var (gym, member) = await SeedAsync(cap: 10_000);
        await using var ctx = As(member.Id, member.Email!);
        var ledger = ctx.Get<IPointsLedger>();

        Assert.True((await ledger.EarnAsync(Earn(gym, member, 300))).IsSuccess);
        var second = await ledger.EarnAsync(Earn(gym, member, 250));
        Assert.Equal((550, 550, 2), (second.Value!.Balance, second.Value.LifetimePoints, second.Value.LevelNumber));
        var spend = await ledger.SpendAsync(new PointsSpendRequest(gym.Id, member.Id, 100, PointReason.ShopSpend, Guid.NewGuid().ToString(), DateTimeOffset.UtcNow));
        Assert.Equal(450, spend.Value!.Balance);

        var state = await StateAsync(gym, member);
        Assert.Equal((450, 550, 2, 450), state);
    }

    /// <summary>Points above the daily cap are cut and the row keeps the original amount; a full day gives a 0-point row.</summary>
    [Fact]
    public async Task Daily_cap_cuts_points_and_keeps_the_original()
    {
        var (gym, member) = await SeedAsync();
        await using var ctx = As(member.Id, member.Email!);
        var ledger = ctx.Get<IPointsLedger>();

        var first = await ledger.EarnAsync(Earn(gym, member, 200));
        var second = await ledger.EarnAsync(Earn(gym, member, 200));
        var third = await ledger.EarnAsync(Earn(gym, member, 50));

        Assert.Equal((200, (int?)null), (first.Value!.Points, first.Value.OriginalPoints));
        Assert.Equal((100, (int?)200), (second.Value!.Points, second.Value.OriginalPoints));
        Assert.Equal((0, (int?)50), (third.Value!.Points, third.Value.OriginalPoints));
        Assert.Equal((300, 300, 1, 300), await StateAsync(gym, member));
    }

    /// <summary>The next gym-local day starts a new cap; staff awards, challenge bonuses and refunds do not count toward it.</summary>
    [Fact]
    public async Task Cap_resets_the_next_day_and_uncapped_awards_ignore_it()
    {
        var (gym, member) = await SeedAsync();
        await using var ctx = As(member.Id, member.Email!);
        var ledger = ctx.Get<IPointsLedger>();

        await ledger.EarnAsync(Earn(gym, member, 300));
        var nextDay = await ledger.EarnAsync(Earn(gym, member, 120, day: Today.AddDays(1)));
        var bonus = await ledger.EarnAsync(Earn(gym, member, 250, capped: false, day: Today.AddDays(1), reason: PointReason.ChallengeBonus));
        // A challenge prize is never cut by the cap even if the caller forgets to say so, and does not use up the day's 300.
        var prize = await ledger.EarnAsync(Earn(gym, member, 250, capped: true, day: Today.AddDays(1), reason: PointReason.ChallengeBonus));
        var afterPrize = await ledger.EarnAsync(Earn(gym, member, 100, day: Today.AddDays(1)));

        Assert.Equal(120, nextDay.Value!.Points);
        Assert.Equal((250, (int?)null), (bonus.Value!.Points, bonus.Value.OriginalPoints));
        Assert.Equal((250, (int?)null), (prize.Value!.Points, prize.Value.OriginalPoints));
        Assert.Equal(100, afterPrize.Value!.Points);
        Assert.Equal((1020, 1020, 2, 1020), await StateAsync(gym, member));
    }

    /// <summary>An uncapped award dated on another day neither reopens today's cap nor moves the counter's date; a capped award dated before today is paid without touching today's counter.</summary>
    [Fact]
    public async Task Awards_dated_on_other_days_do_not_reopen_todays_cap()
    {
        var (gym, member) = await SeedAsync();
        await using var ctx = As(member.Id, member.Email!);
        var ledger = ctx.Get<IPointsLedger>();

        await ledger.EarnAsync(Earn(gym, member, 300));
        var yesterdayPrize = await ledger.EarnAsync(Earn(gym, member, 100, capped: false, day: Today.AddDays(-1), reason: PointReason.ChallengeBonus));
        var moreToday = await ledger.EarnAsync(Earn(gym, member, 50));
        var correction = await ledger.EarnAsync(Earn(gym, member, 80, day: Today.AddDays(-1)));
        var stillToday = await ledger.EarnAsync(Earn(gym, member, 50));

        Assert.Equal(100, yesterdayPrize.Value!.Points);
        Assert.Equal(0, moreToday.Value!.Points);
        Assert.Equal(80, correction.Value!.Points);
        Assert.Equal(0, stillToday.Value!.Points);
        Assert.Equal((480, 480, 1, 480), await StateAsync(gym, member));
    }

    /// <summary>Five awards at the same moment still add up to the cap and no more.</summary>
    [Fact]
    public async Task Parallel_awards_cannot_pass_the_cap()
    {
        var (gym, member) = await SeedAsync();

        var results = await Task.WhenAll(Enumerable.Range(0, 5).Select(async _ =>
        {
            await using var ctx = As(member.Id, member.Email!);
            return await ctx.Get<IPointsLedger>().EarnAsync(Earn(gym, member, 100));
        }));

        Assert.All(results, r => Assert.True(r.IsSuccess));
        Assert.Equal(300, results.Sum(r => r.Value!.Points));
        Assert.Equal((300, 300, 1, 300), await StateAsync(gym, member));
    }

    /// <summary>A double-points window multiplies an award that asks for it (the check-in rule) and stores the multiplier; the cap then applies to the doubled amount; other awards are never doubled.</summary>
    [Fact]
    public async Task Double_window_multiplies_and_the_cap_still_applies()
    {
        var (gym, member) = await SeedAsync();
        await using (var db = SeedDb())
        {
            db.DoublePointsWindows.Add(new DoublePointsWindow
            {
                Id = Guid.NewGuid(), WorkspaceId = gym.Id, Name = "Weekend", StartsAt = DateTimeOffset.UtcNow.AddHours(-1),
                EndsAt = DateTimeOffset.UtcNow.AddHours(1), Multiplier = 2, CreatedAt = DateTimeOffset.UtcNow,
            });
            await db.SaveChangesAsync();
        }

        await using var ctx = As(member.Id, member.Email!);
        var ledger = ctx.Get<IPointsLedger>();
        var doubled = await ledger.EarnAsync(Earn(gym, member, 100, doubled: true));
        var cut = await ledger.EarnAsync(Earn(gym, member, 150, doubled: true));
        var outside = await ledger.EarnAsync(Earn(gym, member, 10, day: Today.AddDays(1), at: DateTimeOffset.UtcNow.AddDays(1), doubled: true));
        var notCheckIn = await ledger.EarnAsync(Earn(gym, member, 5, day: Today.AddDays(2)));

        Assert.Equal((200, 2m, (int?)null), (doubled.Value!.Points, doubled.Value.Multiplier, doubled.Value.OriginalPoints));
        Assert.Equal((100, (int?)300), (cut.Value!.Points, cut.Value.OriginalPoints));
        Assert.Equal((10, (decimal?)null), (outside.Value!.Points, outside.Value.Multiplier));
        Assert.Equal((5, (decimal?)null), (notCheckIn.Value!.Points, notCheckIn.Value.Multiplier));
    }

    /// <summary>The same idempotency key pays once: the second call changes nothing and returns the first row.</summary>
    [Fact]
    public async Task Repeated_key_pays_once()
    {
        var (gym, member) = await SeedAsync();
        await using var ctx = As(member.Id, member.Email!);
        var ledger = ctx.Get<IPointsLedger>();
        var key = $"checkin:{Guid.NewGuid()}";

        var first = await ledger.EarnAsync(Earn(gym, member, 50, key));
        var again = await ledger.EarnAsync(Earn(gym, member, 50, key));

        Assert.False(first.Value!.WasReplay);
        Assert.True(again.Value!.WasReplay);
        Assert.Equal(first.Value.TransactionId, again.Value.TransactionId);
        Assert.Equal((50, 50, 1, 50), await StateAsync(gym, member));
    }

    /// <summary>A key already used by another member is a conflict, never someone else's result.</summary>
    [Fact]
    public async Task A_key_used_by_someone_else_is_refused()
    {
        var (gym, member) = await SeedAsync();
        var (_, other) = await SeedAsync();
        await using var ctx = As(member.Id, member.Email!);
        var ledger = ctx.Get<IPointsLedger>();
        var key = Guid.NewGuid().ToString();
        await ledger.EarnAsync(Earn(gym, member, 50, key));

        var result = await ledger.EarnAsync(Earn(gym, other, 50, key));

        Assert.Equal("Points.IdempotencyKeyReused", result.Error.Code);
    }

    /// <summary>A spend above the balance is 409 and changes nothing; spending does not lower lifetime points; parallel spends cannot both pass.</summary>
    [Fact]
    public async Task Spend_never_goes_below_zero()
    {
        var (gym, member) = await SeedAsync();
        await using var ctx = As(member.Id, member.Email!);
        var ledger = ctx.Get<IPointsLedger>();
        await ledger.EarnAsync(Earn(gym, member, 100));

        var tooMuch = await ledger.SpendAsync(new PointsSpendRequest(gym.Id, member.Id, 101, PointReason.ShopSpend, Guid.NewGuid().ToString(), DateTimeOffset.UtcNow));
        Assert.Equal("Points.InsufficientBalance", tooMuch.Error.Code);

        var results = await Task.WhenAll(Enumerable.Range(0, 2).Select(async _ =>
        {
            await using var inner = As(member.Id, member.Email!);
            return await inner.Get<IPointsLedger>().SpendAsync(
                new PointsSpendRequest(gym.Id, member.Id, 80, PointReason.ShopSpend, Guid.NewGuid().ToString(), DateTimeOffset.UtcNow));
        }));

        Assert.Equal(1, results.Count(r => r.IsSuccess));
        Assert.Equal((20, 100, 1, 20), await StateAsync(gym, member));
    }

    /// <summary>A spend with no points row, and a non-positive amount, are refused.</summary>
    [Fact]
    public async Task Spend_without_points_and_bad_amounts_are_refused()
    {
        var (gym, member) = await SeedAsync();
        await using var ctx = As(member.Id, member.Email!);
        var ledger = ctx.Get<IPointsLedger>();

        var none = await ledger.SpendAsync(new PointsSpendRequest(gym.Id, member.Id, 10, PointReason.ShopSpend, Guid.NewGuid().ToString(), DateTimeOffset.UtcNow));
        var zero = await ledger.EarnAsync(Earn(gym, member, 0));
        var negative = await ledger.SpendAsync(new PointsSpendRequest(gym.Id, member.Id, -5, PointReason.ShopSpend, Guid.NewGuid().ToString(), DateTimeOffset.UtcNow));

        Assert.Equal("Points.InsufficientBalance", none.Error.Code);
        Assert.Equal("Points.InvalidAmount", zero.Error.Code);
        Assert.Equal("Points.InvalidAmount", negative.Error.Code);
    }

    /// <summary>Only an enabled rule that pays something is returned.</summary>
    [Fact]
    public async Task Rule_points_come_only_from_enabled_rules()
    {
        var (gym, member) = await SeedAsync();
        await using (var db = SeedDb())
        {
            db.PointRules.AddRange(
                new PointRule { Id = Guid.NewGuid(), WorkspaceId = gym.Id, Code = PointRuleCodes.CheckIn, Points = 50, CreatedAt = DateTimeOffset.UtcNow },
                new PointRule { Id = Guid.NewGuid(), WorkspaceId = gym.Id, Code = PointRuleCodes.Visit6, Points = 100, IsEnabled = false, CreatedAt = DateTimeOffset.UtcNow },
                new PointRule { Id = Guid.NewGuid(), WorkspaceId = gym.Id, Code = PointRuleCodes.Streak3, Points = 0, CreatedAt = DateTimeOffset.UtcNow });
            await db.SaveChangesAsync();
        }

        await using var ctx = As(member.Id, member.Email!);
        var ledger = ctx.Get<IPointsLedger>();
        Assert.Equal(50, await ledger.GetRulePointsAsync(gym.Id, PointRuleCodes.CheckIn));
        Assert.Null(await ledger.GetRulePointsAsync(gym.Id, PointRuleCodes.Visit6));
        Assert.Null(await ledger.GetRulePointsAsync(gym.Id, PointRuleCodes.Streak3));
        Assert.Null(await ledger.GetRulePointsAsync(gym.Id, PointRuleCodes.BuddyDay));
    }

    /// <summary>A refund raises only the balance: no double window, no cap, no change to lifetime points or level; the same key refunds once.</summary>
    [Fact]
    public async Task Refund_gives_back_balance_only()
    {
        var (gym, member) = await SeedAsync();
        await using (var db = SeedDb())
        {
            db.DoublePointsWindows.Add(new DoublePointsWindow
            {
                Id = Guid.NewGuid(), WorkspaceId = gym.Id, Name = "Now", StartsAt = DateTimeOffset.UtcNow.AddHours(-1),
                EndsAt = DateTimeOffset.UtcNow.AddHours(1), Multiplier = 2, CreatedAt = DateTimeOffset.UtcNow,
            });
            await db.SaveChangesAsync();
        }

        await using var ctx = As(member.Id, member.Email!);
        var ledger = ctx.Get<IPointsLedger>();
        await ledger.EarnAsync(Earn(gym, member, 300));
        await ledger.SpendAsync(new PointsSpendRequest(gym.Id, member.Id, 200, PointReason.ShopSpend, Guid.NewGuid().ToString(), DateTimeOffset.UtcNow));
        var key = $"refund:{Guid.NewGuid()}";

        var refund = await ledger.RefundAsync(new PointsRefundRequest(gym.Id, member.Id, 200, key, DateTimeOffset.UtcNow));
        var again = await ledger.RefundAsync(new PointsRefundRequest(gym.Id, member.Id, 200, key, DateTimeOffset.UtcNow));

        Assert.Equal((200, (int?)null, (decimal?)null, 300), (refund.Value!.Points, refund.Value.OriginalPoints, refund.Value.Multiplier, refund.Value.Balance));
        Assert.True(again.Value!.WasReplay);
        Assert.Equal((300, 300, 1, 300), await StateAsync(gym, member));
        Assert.Equal("Points.InvalidAmount", (await ledger.RefundAsync(new PointsRefundRequest(gym.Id, member.Id, 0, "x", DateTimeOffset.UtcNow))).Error.Code);
    }

    /// <summary>
    /// A spend inside a transaction the caller already opened joins it: rolling the caller back undoes the spend, committing keeps it,
    /// and a repeated key inside that transaction answers the first result without ending the caller's transaction.
    /// </summary>
    [Fact]
    public async Task Spend_joins_the_callers_open_transaction()
    {
        var (gym, member) = await SeedAsync();
        await using var ctx = As(member.Id, member.Email!);
        var ledger = ctx.Get<IPointsLedger>();
        await ledger.EarnAsync(Earn(gym, member, 100));
        var db = ctx.Get<Core.Infrastructure.Persistence.CoreDbContext>();

        // A retrying execution strategy only accepts a user transaction that runs inside the strategy, as the shop repository does.
        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var outer = await db.Database.BeginTransactionAsync();
            var spent = await ledger.SpendAsync(new PointsSpendRequest(gym.Id, member.Id, 30, PointReason.ShopSpend, "joined-1", DateTimeOffset.UtcNow));
            Assert.Equal(70, spent.Value!.Balance);
            await outer.RollbackAsync();
        });
        Assert.Equal((100, 100, 1, 100), await StateAsync(gym, member));

        await strategy.ExecuteAsync(async () =>
        {
            await using var outer = await db.Database.BeginTransactionAsync();
            await ledger.SpendAsync(new PointsSpendRequest(gym.Id, member.Id, 30, PointReason.ShopSpend, "joined-2", DateTimeOffset.UtcNow));
            var again = await ledger.SpendAsync(new PointsSpendRequest(gym.Id, member.Id, 30, PointReason.ShopSpend, "joined-2", DateTimeOffset.UtcNow));
            Assert.True(again.Value!.WasReplay);
            var tooMuch = await ledger.SpendAsync(new PointsSpendRequest(gym.Id, member.Id, 500, PointReason.ShopSpend, "joined-3", DateTimeOffset.UtcNow));
            Assert.Equal("Points.InsufficientBalance", tooMuch.Error.Code);
            await outer.CommitAsync();
        });
        Assert.Equal((70, 100, 1, 70), await StateAsync(gym, member));
    }
}
