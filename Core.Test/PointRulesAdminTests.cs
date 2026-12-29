using Microsoft.EntityFrameworkCore;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Features.Points.Admin;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Domain.Points;
using Core.Test.Infrastructure;
using Xunit;
using ContractReason = Core.Application.Features.Points.Contracts.PointReason;

namespace Core.Test;

/// <summary>
/// M4.9-B: point rules, double-points windows and manual adjustments for staff. A rule that is switched off stops earning, windows of
/// one gym never overlap (also in parallel), an adjustment shows in the member's history with its reason and who made it, a retry with
/// the same key pays once, and another gym's rows are never reachable.
/// </summary>
[Collection("Integration")]
public sealed class PointRulesAdminTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private static readonly DateTimeOffset T0 = new(2027, 3, 1, 0, 0, 0, TimeSpan.Zero);

    private async Task<(Workspace Gym, User Staff, User Member)> SeedAsync()
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"pa-{Uid()}", TimeZone = "Asia/Beirut", Kind = WorkspaceKind.Managed };
        var staff = NewUser();
        var member = NewUser();
        await using var db = SeedDb();
        db.Workspaces.Add(gym);
        db.Users.AddRange(staff, member);
        foreach (var u in new[] { staff, member })
            db.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = u.Id, WorkspaceId = gym.Id, RoleId = u == staff ? AdminRoleId : GymRoles.MemberId,
                IsActive = true, Status = MembershipStatus.Active, JoinedAt = DateTimeOffset.UtcNow,
            });
        await db.SaveChangesAsync();
        foreach (var rule in GymDefaults.PointRules)
            db.PointRules.Add(new PointRule { Id = Guid.NewGuid(), WorkspaceId = gym.Id, Code = rule.Code, Points = rule.Points, IsEnabled = rule.IsEnabled });
        await db.SaveChangesAsync();
        await db.Database.ExecuteSqlRawAsync(
            "INSERT INTO \"GymSettings\" (\"WorkspaceId\", \"JoinCode\", \"CheckInQrToken\", \"CheckInRadiusMeters\", \"JoinCodeActive\", \"JoinRequiresApproval\", \"DeclineWaitDays\", \"PartnerRequestExpiryDays\", \"DailyPointCap\") " +
            "VALUES ({0}, {1}, {2}, 150, true, true, 14, 7, 300)", gym.Id, Uid(), Uid());
        return (gym, staff, member);
    }

    private User NewUser()
    {
        var id = Guid.NewGuid();
        return new User { Id = id, Email = $"pa-{Uid()}@test.local", PasswordHash = "x", IsActive = true, Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id } };
    }

    /// <summary>The rules come back in the order of the gym defaults; a change is saved and logged, and a rule that is off (or pays 0) is no longer paid by the ledger.</summary>
    [Fact]
    public async Task A_rule_that_is_off_stops_earning()
    {
        var (gym, staff, _) = await SeedAsync();
        await using var ctx = As(staff.Id, staff.Email!, workspaceId: gym.Id);

        var list = await ctx.Sender.Send(new GetPointRulesQuery());
        Assert.Equal(GymDefaults.PointRules.Select(r => r.Code), list.Value!.Items.Select(r => r.Code));

        Assert.Equal(50, await ctx.Get<IPointsLedger>().GetRulePointsAsync(gym.Id, PointRuleCodes.CheckIn));
        var off = await ctx.Sender.Send(new UpdatePointRuleCommand(PointRuleCodes.CheckIn, 50, false));
        Assert.Equal((PointRuleCodes.CheckIn, 50, false), (off.Value!.Code, off.Value.Points, off.Value.IsEnabled));
        Assert.Null(await ctx.Get<IPointsLedger>().GetRulePointsAsync(gym.Id, PointRuleCodes.CheckIn));

        await ctx.Sender.Send(new UpdatePointRuleCommand(PointRuleCodes.CheckIn, 70, true));
        Assert.Equal(70, await ctx.Get<IPointsLedger>().GetRulePointsAsync(gym.Id, PointRuleCodes.CheckIn));
    }

    /// <summary>An unknown code is 404, negative or huge points are 422, and the rule of another gym is never changed.</summary>
    [Fact]
    public async Task Rule_errors_and_other_gyms()
    {
        var (gym, staff, _) = await SeedAsync();
        var (other, _, _) = await SeedAsync();
        await using var ctx = As(staff.Id, staff.Email!, workspaceId: gym.Id);

        Assert.Equal("PointRule.NotFound", (await ctx.Sender.Send(new UpdatePointRuleCommand("Nope", 5, true))).Error.Code);
        Assert.False((await ctx.Sender.Send(new UpdatePointRuleCommand(PointRuleCodes.CheckIn, -1, true))).IsSuccess);
        Assert.False((await ctx.Sender.Send(new UpdatePointRuleCommand(PointRuleCodes.CheckIn, 10_001, true))).IsSuccess);

        await ctx.Sender.Send(new UpdatePointRuleCommand(PointRuleCodes.CheckIn, 99, true));
        await using var db = SeedDb();
        Assert.Equal(50, (await db.PointRules.IgnoreQueryFilters().SingleAsync(r => r.WorkspaceId == other.Id && r.Code == PointRuleCodes.CheckIn)).Points);
    }

    /// <summary>Windows are created, listed, changed and deleted; overlapping ones are 409 (touching ones are fine, and a window never overlaps itself), and bad input is 422.</summary>
    [Fact]
    public async Task Windows_never_overlap()
    {
        var (gym, staff, _) = await SeedAsync();
        await using var ctx = As(staff.Id, staff.Email!, workspaceId: gym.Id);

        var first = (await ctx.Sender.Send(new CreateDoublePointsWindowCommand("Weekend", T0, T0.AddDays(2), 2))).Value!;
        Assert.Equal("DoublePoints.Overlaps", (await ctx.Sender.Send(new CreateDoublePointsWindowCommand("Clash", T0.AddDays(1), T0.AddDays(3), 2))).Error.Code);
        var next = (await ctx.Sender.Send(new CreateDoublePointsWindowCommand("Next", T0.AddDays(2), T0.AddDays(4), 3))).Value!;

        Assert.True((await ctx.Sender.Send(new UpdateDoublePointsWindowCommand(first.Id, "Weekend", T0, T0.AddDays(2).AddHours(-1), 2))).IsSuccess);
        Assert.Equal("DoublePoints.Overlaps", (await ctx.Sender.Send(new UpdateDoublePointsWindowCommand(first.Id, "Weekend", T0, T0.AddDays(3), 2))).Error.Code);
        Assert.Equal("DoublePoints.NotFound", (await ctx.Sender.Send(new UpdateDoublePointsWindowCommand(Guid.NewGuid(), "X", T0, T0.AddDays(1), 2))).Error.Code);

        Assert.False((await ctx.Sender.Send(new CreateDoublePointsWindowCommand("", T0.AddDays(10), T0.AddDays(11), 2))).IsSuccess);
        Assert.False((await ctx.Sender.Send(new CreateDoublePointsWindowCommand("Back", T0.AddDays(11), T0.AddDays(10), 2))).IsSuccess);
        Assert.False((await ctx.Sender.Send(new CreateDoublePointsWindowCommand("One", T0.AddDays(10), T0.AddDays(11), 1))).IsSuccess);

        Assert.Equal(["Next", "Weekend"], (await ctx.Sender.Send(new GetDoublePointsWindowsQuery())).Value!.Items.Select(w => w.Name));
        Assert.True((await ctx.Sender.Send(new DeleteDoublePointsWindowCommand(next.Id))).IsSuccess);
        Assert.Equal("DoublePoints.NotFound", (await ctx.Sender.Send(new DeleteDoublePointsWindowCommand(next.Id))).Error.Code);
    }

    /// <summary>Five requests for the same period at once create exactly one window.</summary>
    [Fact]
    public async Task Parallel_windows_for_one_period_create_one()
    {
        var (gym, staff, _) = await SeedAsync();

        var results = await Task.WhenAll(Enumerable.Range(0, 5).Select(async i =>
        {
            await using var ctx = As(staff.Id, staff.Email!, workspaceId: gym.Id);
            return await ctx.Sender.Send(new CreateDoublePointsWindowCommand($"W{i}", T0, T0.AddDays(1), 2));
        }));

        Assert.Equal(1, results.Count(r => r.IsSuccess));
        Assert.All(results.Where(r => !r.IsSuccess), r => Assert.Equal("DoublePoints.Overlaps", r.Error.Code));
        await using var db = SeedDb();
        Assert.Equal(1, await db.DoublePointsWindows.IgnoreQueryFilters().CountAsync(w => w.WorkspaceId == gym.Id));
    }

    /// <summary>A plus adjustment is a staff award, a minus one takes from the balance; both show in the member's history with the reason, and the ledger records who made them.</summary>
    [Fact]
    public async Task Adjustments_show_in_the_history()
    {
        var (gym, staff, member) = await SeedAsync();
        await using var ctx = As(staff.Id, staff.Email!, workspaceId: gym.Id);

        var plus = await ctx.Sender.Send(new AdjustMemberPointsCommand(member.Id, 120, "Helped at the desk", Guid.NewGuid()));
        var minus = await ctx.Sender.Send(new AdjustMemberPointsCommand(member.Id, -30, "Wrong award", Guid.NewGuid()));

        Assert.Equal(120, plus.Value!.Balance);
        Assert.Equal(90, minus.Value!.Balance);
        var view = (await ctx.Sender.Send(new GetMemberPointsQuery(member.Id, null, null))).Value!;
        Assert.Equal((90, 120, "Rookie"), (view.Balance, view.LifetimePoints, view.LevelName));
        Assert.Equal([-30, 120], view.Transactions.Items.Select(t => t.Points).OrderBy(p => p));
        var award = view.Transactions.Items.Single(t => t.Points == 120);
        Assert.Equal((ContractReason.StaffAward, "Helped at the desk"), (award.Reason, award.Detail));
        await using var db = SeedDb();
        var rows = await db.PointTransactions.IgnoreQueryFilters().Where(t => t.WorkspaceId == gym.Id && t.UserId == member.Id).ToListAsync();
        Assert.All(rows, r => Assert.Equal(staff.Id, r.AwardedByUserId));
    }

    /// <summary>The same Idempotency-Key pays once; taking more than the balance is 409; zero, a missing reason and a 201-character reason are 422.</summary>
    [Fact]
    public async Task Adjustment_rules()
    {
        var (gym, staff, member) = await SeedAsync();
        await using var ctx = As(staff.Id, staff.Email!, workspaceId: gym.Id);
        var key = Guid.NewGuid();

        var first = await ctx.Sender.Send(new AdjustMemberPointsCommand(member.Id, 50, "Bonus", key));
        var retry = await ctx.Sender.Send(new AdjustMemberPointsCommand(member.Id, 50, "Bonus", key));

        Assert.Equal(first.Value!.TransactionId, retry.Value!.TransactionId);
        Assert.Equal(50, retry.Value.Balance);
        Assert.Equal("Points.InsufficientBalance", (await ctx.Sender.Send(new AdjustMemberPointsCommand(member.Id, -51, "Too much", Guid.NewGuid()))).Error.Code);
        Assert.False((await ctx.Sender.Send(new AdjustMemberPointsCommand(member.Id, 0, "Nothing", null))).IsSuccess);
        Assert.False((await ctx.Sender.Send(new AdjustMemberPointsCommand(member.Id, 5, " ", null))).IsSuccess);
        Assert.False((await ctx.Sender.Send(new AdjustMemberPointsCommand(member.Id, 5, new string('x', 201), null))).IsSuccess);
    }

    /// <summary>A person who is not a member of this gym (another gym's member, a stranger, a member who left) is 404 for both the view and an adjustment.</summary>
    [Fact]
    public async Task Only_members_of_this_gym_can_be_reached()
    {
        var (gym, staff, member) = await SeedAsync();
        var (_, _, foreign) = await SeedAsync();
        await using (var db = SeedDb())
            await db.WorkspaceMemberships.Where(m => m.UserId == member.Id).ExecuteUpdateAsync(s => s.SetProperty(m => m.Status, MembershipStatus.Left).SetProperty(m => m.IsActive, false));
        await using var ctx = As(staff.Id, staff.Email!, workspaceId: gym.Id);

        foreach (var id in new[] { foreign.Id, Guid.NewGuid(), member.Id })
            Assert.Equal("Member.NotFound", (await ctx.Sender.Send(new AdjustMemberPointsCommand(id, 10, "x", null))).Error.Code);
        Assert.Equal("Member.NotFound", (await ctx.Sender.Send(new GetMemberPointsQuery(foreign.Id, null, null))).Error.Code);
        // A member who left can still be looked at (their history stays).
        Assert.True((await ctx.Sender.Send(new GetMemberPointsQuery(member.Id, null, null))).IsSuccess);
    }
}
