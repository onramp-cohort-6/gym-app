using Core.Application.Common;
using Core.Application.Common.GymTime;
using Core.Application.Features.Comeback.Commands;
using Core.Application.Features.Comeback.Contracts;
using Core.Application.Features.Comeback.Queries;
using Core.Domain.CheckIns;
using Core.Domain.Comeback;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;
using CaseStatus = Core.Domain.Comeback.ComebackCaseStatus;

namespace Core.Test;

/// <summary>M10.5-B (#230): the Comeback rule routes and the candidates list.</summary>
[Collection("Integration")]
public sealed class GymComebackTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private static readonly TimeZoneInfo Beirut = TimeZoneInfo.FindSystemTimeZoneById("Asia/Beirut");

    private static DateOnly Today => GymTime.Today(DateTimeOffset.UtcNow, Beirut);

    /// <summary>Monday five weeks back, so visits seeded from it are always more than 14 days old.</summary>
    private static DateOnly FiveWeeksAgo => GymTime.StartOfWeek(Today.AddDays(-35));

    /// <summary>Two weeks of three visits each.</summary>
    private static DateOnly[] TwoStrongWeeks() =>
        [.. new[] { 0, 1, 2, 7, 8, 9 }.Select(d => FiveWeeksAgo.AddDays(d))];

    private sealed record Gym(Guid Id, User Admin);

    private async Task<User> SeedUserAsync(
        Guid gymId, Guid roleId, MembershipStatus status = MembershipStatus.Active, params DateOnly[] visits)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"cb-{Uid()}@test.local", PasswordHash = "x", IsActive = true, EmailVerified = true, FirstName = "Cam",
            LastName = "Back", LastWorkspaceId = gymId,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = id, WorkspaceId = gymId, RoleId = roleId, Status = status,
            IsActive = status == MembershipStatus.Active, JoinedAt = DateTimeOffset.UtcNow.AddDays(-90),
        });
        foreach (var day in visits)
            db.CheckIns.Add(Visit(gymId, id, day));
        await db.SaveChangesAsync();
        return user;
    }

    private static CheckIn Visit(Guid gymId, Guid userId, DateOnly day) => new()
    {
        Id = Guid.NewGuid(), WorkspaceId = gymId, UserId = userId, LocalDate = day,
        CheckedInAt = GymTime.ToUtcLenient(day, new TimeOnly(12, 0), Beirut), Status = CheckInStatus.Accepted,
    };

    private async Task<Gym> SeedGymAsync(WorkspaceKind kind = WorkspaceKind.Managed)
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"cb-{Uid()}", TimeZone = "Asia/Beirut", Kind = kind };
        await using (var db = SeedDb())
        {
            db.Workspaces.Add(workspace);
            await db.SaveChangesAsync();
        }

        return new Gym(workspace.Id, await SeedUserAsync(workspace.Id, AdminRoleId));
    }

    private static SaveComebackRuleRequest Rule(string name = "Regulars", int inactiveDays = 14, bool enabled = true) =>
        new(name, inactiveDays, 2, 56, 30, "We miss you", 20, enabled);

    private async Task<Result<ComebackRuleDto>> SaveRuleAsync(Gym gym, SaveComebackRuleRequest body, Guid? id = null)
    {
        await using var ctx = As(gym.Admin.Id, gym.Admin.Email!, workspaceId: gym.Id);
        return await ctx.Sender.Send(new SaveComebackRuleCommand(id, body));
    }

    private async Task ScanAsync()
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new RunComebackScanCommand());
        Assert.True(result.IsSuccess, result.IsSuccess ? "" : result.Error.Code);
    }

    private async Task<List<ComebackCase>> CasesAsync(Gym gym)
    {
        await using var db = SeedDb();
        return await db.ComebackCases.IgnoreQueryFilters().AsNoTracking().Where(c => c.WorkspaceId == gym.Id).ToListAsync();
    }

    /// <summary>The list shows the member, the rule and the days away; a member who comes back before approval shows as Returned.</summary>
    [Fact]
    public async Task Candidates_are_listed_and_a_return_closes_the_waiting_case()
    {
        var gym = await SeedGymAsync();
        Assert.True((await SaveRuleAsync(gym, Rule("Short", 14))).IsSuccess);
        Assert.True((await SaveRuleAsync(gym, Rule("Long", 21))).IsSuccess);
        var other = await SeedGymAsync();
        var member = await SeedUserAsync(gym.Id, GymRoles.MemberId, visits: TwoStrongWeeks());
        await ScanAsync();

        async Task<ComebackCaseDto> OnlyCaseAsync()
        {
            await using var ctx = As(gym.Admin.Id, gym.Admin.Email!, workspaceId: gym.Id);
            var page = await ctx.Sender.Send(new GetComebackCasesQuery(1, 50, null, null));
            Assert.True(page.IsSuccess, page.IsSuccess ? "" : page.Error.Code);
            return Assert.Single(page.Value!.Items);
        }

        var row = await OnlyCaseAsync();
        var days = Today.DayNumber - FiveWeeksAgo.AddDays(9).DayNumber;
        Assert.Equal(days >= 21 ? "Long" : "Short", row.RuleName); // the longer wait wins when both match
        Assert.Equal((member.Id, "Cam Back", days), (row.Member.UserId, row.Member.DisplayName, row.DaysInactive));
        Assert.False(row.Returned);

        await using (var ctx = As(other.Admin.Id, other.Admin.Email!, workspaceId: other.Id))
            Assert.Empty((await ctx.Sender.Send(new GetComebackCasesQuery(1, 50, null, null))).Value!.Items);

        await using (var db = SeedDb())
        {
            var back = Visit(gym.Id, member.Id, Today);
            back.CheckedInAt = DateTimeOffset.UtcNow.AddSeconds(1);
            db.CheckIns.Add(back);
            await db.SaveChangesAsync();
        }

        await ScanAsync();

        var closed = await OnlyCaseAsync();
        Assert.Equal((Core.Application.Features.Comeback.Contracts.ComebackCaseStatus.Returned, true), (closed.Status, closed.Returned));
        Assert.NotNull(Assert.Single(await CasesAsync(gym)).ReturnCheckInId);
    }

    /// <summary>Rules are saved, listed and updated per gym; a bad body, another gym's id and a Personal workspace are refused.</summary>
    [Fact]
    public async Task Rules_are_validated_and_scoped()
    {
        var gym = await SeedGymAsync();
        var saved = await SaveRuleAsync(gym, Rule());
        Assert.True(saved.IsSuccess);
        var updated = await SaveRuleAsync(gym, Rule("Renamed", enabled: false), saved.Value!.Id);
        Assert.Equal(("Renamed", false), (updated.Value!.Name, updated.Value.IsEnabled));

        await using (var ctx = As(gym.Admin.Id, gym.Admin.Email!, workspaceId: gym.Id))
            Assert.Equal("Renamed", Assert.Single((await ctx.Sender.Send(new GetComebackRulesQuery())).Value!.Items).Name);

        Assert.Equal("Comeback.InvalidRule", (await SaveRuleAsync(gym, Rule(inactiveDays: 0))).Error.Code);
        Assert.Equal("Comeback.InvalidRule", (await SaveRuleAsync(gym, Rule(name: "  "))).Error.Code);
        Assert.Equal("Comeback.RuleNotFound", (await SaveRuleAsync(await SeedGymAsync(), Rule(), saved.Value.Id)).Error.Code);
        Assert.Equal("Gym.NotAGym", (await SaveRuleAsync(await SeedGymAsync(WorkspaceKind.Personal), Rule())).Error.Code);
    }
}
