using System.Reflection;
using Core.Application.Common;
using Core.Application.Common.Features;
using Core.Application.Common.GymTime;
using Core.Application.Features.Comeback.Commands;
using Core.Domain.CheckIns;
using Core.Domain.Comeback;
using Core.Domain.Features;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Infrastructure.BackgroundJobs;
using Core.Test.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;
using CaseStatus = Core.Domain.Comeback.ComebackCaseStatus;

namespace Core.Test;

/// <summary>M10.5-E (#617): the streak rule and the daily Comeback scan.</summary>
[Collection("Integration")]
public sealed class GymComebackScanTests(PgContainerFixture pg) : IntegrationTestBase(pg)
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

    private async Task<Guid> SeedRuleAsync(Gym gym, string name = "Regulars", int inactiveDays = 14, bool enabled = true)
    {
        var rule = new ComebackRule
        {
            Id = Guid.NewGuid(), WorkspaceId = gym.Id, Name = name, InactiveDays = inactiveDays, MessageTemplate = "We miss you", IsEnabled = enabled,
        };
        await using var db = SeedDb();
        db.ComebackRules.Add(rule);
        await db.SaveChangesAsync();
        return rule.Id;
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

    /// <summary>A week with no visit breaks the streak, one or two keep it, three or more add one.</summary>
    [Fact]
    public void Streak_follows_the_points_definition()
    {
        var monday = new DateOnly(2026, 11, 2);
        DateOnly[] Week(int week, int visits) => [.. Enumerable.Range(0, visits).Select(d => monday.AddDays(7 * week + d))];

        DateOnly[] kept = [.. Week(0, 3), .. Week(1, 1), .. Week(2, 3)];
        Assert.Equal(2, ComebackStreak.Longest(kept, kept[^1], 56));
        DateOnly[] broken = [.. Week(0, 3), .. Week(2, 3)];
        Assert.Equal(1, ComebackStreak.Longest(broken, broken[^1], 56));
        DateOnly[] old = [.. Week(0, 3), .. Week(1, 3), .. Week(12, 1)];
        Assert.Equal(0, ComebackStreak.Longest(old, old[^1], 56));
    }

    /// <summary>A lapsed regular becomes one candidate; nobody else does, and a second scan adds nothing.</summary>
    [Fact]
    public async Task Scan_finds_lapsed_members_only()
    {
        var gym = await SeedGymAsync();
        await SeedRuleAsync(gym);
        var lapsed = await SeedUserAsync(gym.Id, GymRoles.MemberId, visits: TwoStrongWeeks());
        await SeedUserAsync(gym.Id, GymRoles.MemberId, visits: [.. TwoStrongWeeks(), Today.AddDays(-2)]); // still coming
        await SeedUserAsync(gym.Id, GymRoles.MemberId, visits: [FiveWeeksAgo]); // never had a streak
        await SeedUserAsync(gym.Id, GymRoles.MemberId); // never came
        await SeedUserAsync(gym.Id, GymRoles.CoachId, visits: TwoStrongWeeks()); // staff
        await SeedUserAsync(gym.Id, GymRoles.MemberId, MembershipStatus.Left, TwoStrongWeeks());

        await ScanAsync();
        await ScanAsync();

        var found = Assert.Single(await CasesAsync(gym));
        Assert.Equal((lapsed.Id, CaseStatus.PendingApproval), (found.UserId, found.Status));
        Assert.Equal(FiveWeeksAgo.AddDays(9), found.LastCheckInDate);
        Assert.Null(found.StudyGroup);
    }

    /// <summary>No second case inside the cooldown, and one again once it has passed.</summary>
    [Fact]
    public async Task Cooldown_holds_back_a_second_case()
    {
        var gym = await SeedGymAsync();
        await SeedRuleAsync(gym);
        await SeedUserAsync(gym.Id, GymRoles.MemberId, visits: TwoStrongWeeks());
        await ScanAsync();

        async Task CloseAsync(int daysAgo)
        {
            await using var db = SeedDb();
            await db.ComebackCases.IgnoreQueryFilters().Where(c => c.WorkspaceId == gym.Id).ExecuteUpdateAsync(s => s
                .SetProperty(c => c.Status, CaseStatus.Rejected)
                .SetProperty(c => c.DetectedAt, DateTimeOffset.UtcNow.AddDays(-daysAgo)));
        }

        await CloseAsync(5);
        await ScanAsync();
        Assert.Single(await CasesAsync(gym));

        await CloseAsync(31);
        await ScanAsync();
        Assert.Equal(2, (await CasesAsync(gym)).Count);
    }

    /// <summary>Disabled rules and a switched-off feature produce nothing.</summary>
    [Fact]
    public async Task Scan_respects_the_rule_and_feature_switches()
    {
        var disabled = await SeedGymAsync();
        await SeedRuleAsync(disabled, enabled: false);
        await SeedUserAsync(disabled.Id, GymRoles.MemberId, visits: TwoStrongWeeks());

        var off = await SeedGymAsync();
        await SeedRuleAsync(off);
        await SeedUserAsync(off.Id, GymRoles.MemberId, visits: TwoStrongWeeks());
        await using (var db = SeedDb())
        {
            db.FeatureSwitches.Add(new FeatureSwitch
            {
                Id = Guid.NewGuid(), Key = FeatureRegistry.Keys.GymComeback, Level = FeatureLevel.Organisation, ScopeId = off.Id, Enabled = false,
            });
            await db.SaveChangesAsync();
        }

        await ScanAsync();

        Assert.Empty(await CasesAsync(disabled));
        Assert.Empty(await CasesAsync(off));
    }

    /// <summary>The rule with the longer wait wins when both match; a member who comes back before approval becomes Returned.</summary>
    [Fact]
    public async Task A_return_closes_the_waiting_case()
    {
        var gym = await SeedGymAsync();
        await SeedRuleAsync(gym, "Short", 14);
        var longRule = await SeedRuleAsync(gym, "Long", 15);
        var member = await SeedUserAsync(gym.Id, GymRoles.MemberId, visits: TwoStrongWeeks());
        await ScanAsync();
        Assert.Equal(longRule, Assert.Single(await CasesAsync(gym)).RuleId);

        await using (var db = SeedDb())
        {
            var back = Visit(gym.Id, member.Id, Today);
            back.CheckedInAt = DateTimeOffset.UtcNow.AddSeconds(1);
            db.CheckIns.Add(back);
            await db.SaveChangesAsync();
        }

        await ScanAsync();

        var closed = Assert.Single(await CasesAsync(gym));
        Assert.Equal(CaseStatus.Returned, closed.Status);
        Assert.NotNull(closed.ReturnCheckInId);
    }

    /// <summary>The daily job is seeded and known to the scheduler.</summary>
    [Fact]
    public async Task Scan_job_is_registered()
    {
        await using var db = SeedDb();
        var job = await db.JobDefinitions.SingleAsync(j => j.Key == "ComebackScan");
        Assert.Equal((Core.Domain.Jobs.JobDefinition.ComebackScanId, "0 3 * * *", true), (job.Id, job.CronExpression, job.IsEnabled));
        var isKnown = typeof(HangfireJobScheduler).GetMethod("IsKnownKey", BindingFlags.NonPublic | BindingFlags.Static)!;
        Assert.True((bool)isKnown.Invoke(null, [job.Key])!);
    }
}
