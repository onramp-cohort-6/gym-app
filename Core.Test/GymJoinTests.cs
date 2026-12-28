using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Core.Application.Features.Gyms.Commands.JoinGymByCode;
using Core.Application.Features.Gyms.Commands.RegenerateJoinCode;
using Core.Application.Features.Gyms.Contracts;
using Core.Application.Features.Gyms.Queries.PreviewJoin;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Infrastructure.Persistence;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>Joining a gym with its join code, and regenerating the code (gym admin).</summary>
[Collection("Integration")]
public sealed class GymJoinTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private CoreDbContext TenantDb(TenantScope scope)
        => new(new DbContextOptionsBuilder<CoreDbContext>().UseNpgsql(pg.ConnectionString).Options, scope);

    private static TenantScope Bypassed(out IDisposable release)
    {
        var scope = new TenantScope(NullLogger<TenantScope>.Instance);
        release = scope.Bypass("test setup");
        return scope;
    }

    private async Task<(Workspace Gym, string Code)> SeedGymAsync(bool active = true, string? timeZone = "Asia/Riyadh", bool requiresApproval = false)
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"gym-{Uid()}", TimeZone = timeZone, Kind = WorkspaceKind.Managed };
        var code = "T" + Guid.NewGuid().ToString("N")[..7].ToUpperInvariant();

        await using (var seed = SeedDb())
        {
            seed.Workspaces.Add(gym);
            await seed.SaveChangesAsync();
        }

        var scope = Bypassed(out var release);
        using (release)
        await using (var db = TenantDb(scope))
        {
            db.GymSettings.Add(new GymSettings
            {
                WorkspaceId = gym.Id, JoinCode = code, JoinCodeActive = active, JoinRequiresApproval = requiresApproval, CheckInQrToken = Guid.NewGuid().ToString("N"),
            });
            await db.SaveChangesAsync();
        }

        return (gym, code);
    }

    private async Task<User> SeedUserAsync()
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"u-{Uid()}@test.local", PasswordHash = "x", IsActive = true,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    private async Task<(User Member, string Code)> SeedInviterAsync(
        Workspace gym, MembershipStatus status = MembershipStatus.Active, bool userActive = true)
    {
        var inviter = await SeedUserAsync();
        var code = "M" + Guid.NewGuid().ToString("N")[..9].ToUpperInvariant();
        var membership = new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = inviter.Id, WorkspaceId = gym.Id, RoleId = GymRoles.MemberId, Status = status,
            IsActive = status == MembershipStatus.Active, JoinedAt = DateTimeOffset.UtcNow,
        };
        await using (var db = SeedDb())
        {
            db.WorkspaceMemberships.Add(membership);
            if (!userActive)
                (await db.Users.SingleAsync(u => u.Id == inviter.Id)).IsActive = false;
            await db.SaveChangesAsync();
        }

        var scope = Bypassed(out var release);
        using (release)
        await using (var db = TenantDb(scope))
        {
            db.MemberProfiles.Add(new MemberProfile { WorkspaceMembershipId = membership.Id, WorkspaceId = gym.Id, InviteCode = code });
            await db.SaveChangesAsync();
        }

        return (inviter, code);
    }

    private async Task<WorkspaceMembership> MembershipOfAsync(Guid userId, Guid gymId)
    {
        await using var db = SeedDb();
        return await db.WorkspaceMemberships.AsNoTracking().SingleAsync(m => m.UserId == userId && m.WorkspaceId == gymId);
    }

    /// <summary>A member's invite code joins that member's gym, in any letter case, and stores who invited.</summary>
    [Theory]
    [InlineData(false, MembershipStatus.Active)]
    [InlineData(true, MembershipStatus.Pending)]
    public async Task Join_with_a_member_code_stores_the_referrer(bool requiresApproval, MembershipStatus expected)
    {
        var (gym, gymCode) = await SeedGymAsync(requiresApproval: requiresApproval);
        var (inviter, code) = await SeedInviterAsync(gym);
        var user = await SeedUserAsync();
        var other = await SeedUserAsync();

        await using (var ctx = As(user.Id, user.Email!))
            Assert.True((await ctx.Sender.Send(new JoinGymByCodeCommand($" {code.ToLowerInvariant()} "))).IsSuccess);
        await using (var ctx = As(other.Id, other.Email!))
            Assert.True((await ctx.Sender.Send(new JoinGymByCodeCommand(gymCode))).IsSuccess);

        var joined = await MembershipOfAsync(user.Id, gym.Id);
        Assert.Equal((expected, (Guid?)inviter.Id), (joined.Status, joined.ReferredByUserId));
        Assert.Null((await MembershipOfAsync(other.Id, gym.Id)).ReferredByUserId);
    }

    /// <summary>The code of a member who left, waits for approval or is deactivated, or of a gym with code joining off, is the same 404.</summary>
    [Theory]
    [InlineData(MembershipStatus.Left, true, true)]
    [InlineData(MembershipStatus.Pending, true, true)]
    [InlineData(MembershipStatus.Active, false, true)]
    [InlineData(MembershipStatus.Active, true, false)]
    public async Task An_unusable_member_code_gives_the_generic_error(MembershipStatus status, bool userActive, bool codesOn)
    {
        var (gym, _) = await SeedGymAsync(active: codesOn);
        var (_, code) = await SeedInviterAsync(gym, status, userActive);
        var user = await SeedUserAsync();

        await using var ctx = As(user.Id, user.Email!);
        var result = await ctx.Sender.Send(new JoinGymByCodeCommand(code));

        Assert.Equal("Gym.InvalidJoinCode", result.Error.Code);
    }

    /// <summary>The preview says a code is a member's, and a member cannot join again with their own code.</summary>
    [Fact]
    public async Task Preview_names_a_member_code_and_own_code_is_a_conflict()
    {
        var (gym, _) = await SeedGymAsync();
        var (inviter, code) = await SeedInviterAsync(gym);
        var user = await SeedUserAsync();

        await using (var ctx = As(user.Id, user.Email!))
        {
            var preview = await ctx.Sender.Send(new PreviewJoinQuery(code));
            Assert.Equal(JoinCodeKind.Member, preview.Value!.CodeKind);
        }

        await using (var ctx = As(inviter.Id, inviter.Email!))
            Assert.Equal("Gym.AlreadyMember", (await ctx.Sender.Send(new JoinGymByCodeCommand(code))).Error.Code);
    }

    /// <summary>A valid code adds an active membership (with a profile carrying the gym id) and the code is accepted in any letter case.</summary>
    [Fact]
    public async Task Join_with_valid_code_creates_membership_and_profile()
    {
        var (gym, code) = await SeedGymAsync();
        var user = await SeedUserAsync();

        await using var ctx = As(user.Id, user.Email!);
        var result = await ctx.Sender.Send(new JoinGymByCodeCommand("  " + code.ToLowerInvariant() + " "));

        Assert.True(result.IsSuccess);
        Assert.Equal(gym.Id, result.Value!.GymId);
        Assert.Equal(Core.Application.Features.Gyms.Contracts.GymMemberStatus.Active, result.Value.Status);

        await using var verify = SeedDb();
        var membership = await verify.WorkspaceMemberships.SingleAsync(m => m.UserId == user.Id && m.WorkspaceId == gym.Id);
        Assert.True(membership.IsActive);

        var scope = Bypassed(out var release);
        using (release)
        await using (var db = TenantDb(scope))
        {
            var profile = await db.MemberProfiles.SingleAsync(p => p.WorkspaceMembershipId == membership.Id);
            Assert.Equal(gym.Id, profile.WorkspaceId);
        }
    }

    /// <summary>An unknown code and an inactive code answer the same generic 404, and no membership is created.</summary>
    [Fact]
    public async Task Wrong_and_inactive_codes_give_the_same_generic_error()
    {
        var (inactiveGym, inactiveCode) = await SeedGymAsync(active: false);
        var user = await SeedUserAsync();

        await using var ctx = As(user.Id, user.Email!);
        var wrong = await ctx.Sender.Send(new JoinGymByCodeCommand("NOSUCHCD"));
        var inactive = await ctx.Sender.Send(new JoinGymByCodeCommand(inactiveCode));

        Assert.False(wrong.IsSuccess);
        Assert.False(inactive.IsSuccess);
        Assert.Equal("Gym.InvalidJoinCode", wrong.Error.Code);
        Assert.Equal(wrong.Error.Code, inactive.Error.Code);
        Assert.Equal(wrong.Error.Message, inactive.Error.Message);

        await using var verify = SeedDb();
        Assert.False(await verify.WorkspaceMemberships.AnyAsync(m => m.UserId == user.Id && m.WorkspaceId == inactiveGym.Id));
    }

    /// <summary>Joining gym A with its code never touches gym B: the new membership and profile belong to A only.</summary>
    [Fact]
    public async Task Join_is_isolated_between_gyms()
    {
        var (gymA, codeA) = await SeedGymAsync();
        var (gymB, _) = await SeedGymAsync();
        var user = await SeedUserAsync();

        await using var ctx = As(user.Id, user.Email!);
        Assert.True((await ctx.Sender.Send(new JoinGymByCodeCommand(codeA))).IsSuccess);

        await using var verify = SeedDb();
        Assert.True(await verify.WorkspaceMemberships.AnyAsync(m => m.UserId == user.Id && m.WorkspaceId == gymA.Id));
        Assert.False(await verify.WorkspaceMemberships.AnyAsync(m => m.UserId == user.Id && m.WorkspaceId == gymB.Id));

        var scope = Bypassed(out var release);
        using (release)
        await using (var db = TenantDb(scope))
            Assert.Equal(0, await db.MemberProfiles.CountAsync(p => p.WorkspaceId == gymB.Id));
    }

    /// <summary>A second join with the same code is a conflict, not a second membership.</summary>
    [Fact]
    public async Task Joining_twice_is_a_conflict()
    {
        var (_, code) = await SeedGymAsync();
        var user = await SeedUserAsync();

        await using var ctx = As(user.Id, user.Email!);
        Assert.True((await ctx.Sender.Send(new JoinGymByCodeCommand(code))).IsSuccess);
        var second = await ctx.Sender.Send(new JoinGymByCodeCommand(code));

        Assert.False(second.IsSuccess);
        Assert.Equal("Gym.AlreadyMember", second.Error.Code);
    }

    /// <summary>A gym admin gets a new code: the old one stops working, the new one works.</summary>
    [Fact]
    public async Task Regenerate_replaces_the_code()
    {
        var (gym, oldCode) = await SeedGymAsync();
        var admin = await SeedUserAsync();
        var joiner = await SeedUserAsync();
        await using (var db = SeedDb())
        {
            db.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = admin.Id, WorkspaceId = gym.Id, RoleId = AdminRoleId,
                IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            });
            await db.SaveChangesAsync();
        }

        string newCode;
        await using (var adminCtx = As(admin.Id, admin.Email!, workspaceId: gym.Id))
        {
            var result = await adminCtx.Sender.Send(new RegenerateJoinCodeCommand());
            Assert.True(result.IsSuccess);
            newCode = result.Value!.JoinCode;
            Assert.NotEqual(oldCode, newCode);
            Assert.Equal(JoinCodesLength, newCode.Length);
        }

        await using var joinerCtx = As(joiner.Id, joiner.Email!);
        Assert.False((await joinerCtx.Sender.Send(new JoinGymByCodeCommand(oldCode))).IsSuccess);
        Assert.True((await joinerCtx.Sender.Send(new JoinGymByCodeCommand(newCode))).IsSuccess);
    }

    private const int JoinCodesLength = Core.Application.Features.Gyms.JoinCodes.Length;

    /// <summary>A member who is not a gym admin cannot regenerate the code.</summary>
    [Fact]
    public async Task Regenerate_needs_a_gym_admin()
    {
        var (gym, _) = await SeedGymAsync();
        var member = await SeedUserAsync();
        await using (var db = SeedDb())
        {
            db.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = member.Id, WorkspaceId = gym.Id, RoleId = UserRoleId,
                IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            });
            await db.SaveChangesAsync();
        }

        await using var ctx = As(member.Id, member.Email!, workspaceId: gym.Id);
        var result = await ctx.Sender.Send(new RegenerateJoinCodeCommand());

        Assert.False(result.IsSuccess);
        Assert.Equal("Workspace.NotAdmin", result.Error.Code);
    }

    /// <summary>A gym with no time zone cannot get a join code (daily rules need the gym-local date).</summary>
    [Fact]
    public async Task Regenerate_requires_a_time_zone()
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"gym-{Uid()}", TimeZone = null, Kind = WorkspaceKind.Managed };
        var admin = await SeedUserAsync();
        await using (var db = SeedDb())
        {
            db.Workspaces.Add(gym);
            db.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = admin.Id, WorkspaceId = gym.Id, RoleId = AdminRoleId,
                IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            });
            await db.SaveChangesAsync();
        }

        await using var ctx = As(admin.Id, admin.Email!, workspaceId: gym.Id);
        var result = await ctx.Sender.Send(new RegenerateJoinCodeCommand());

        Assert.False(result.IsSuccess);
        Assert.Equal("Gym.TimeZoneRequired", result.Error.Code);
    }

    /// <summary>With approval on, a join creates a Pending, inactive membership with its own profile and answers status Pending.</summary>
    [Fact]
    public async Task Join_with_approval_on_creates_a_pending_membership()
    {
        var (gym, code) = await SeedGymAsync(requiresApproval: true);
        var user = await SeedUserAsync();

        await using var ctx = As(user.Id, user.Email!);
        var result = await ctx.Sender.Send(new JoinGymByCodeCommand(code));

        Assert.True(result.IsSuccess);
        Assert.Equal(Core.Application.Features.Gyms.Contracts.GymMemberStatus.Pending, result.Value!.Status);
        await using var verify = SeedDb();
        var membership = await verify.WorkspaceMemberships.SingleAsync(m => m.UserId == user.Id && m.WorkspaceId == gym.Id);
        Assert.Equal(MembershipStatus.Pending, membership.Status);
        Assert.False(membership.IsActive);
        Assert.Null(membership.ApprovedAt);
    }

    /// <summary>A Rejected or Left person asking again gets a NEW row and the old row stays as history; an Active one is 409 Gym.AlreadyMember.</summary>
    [Theory]
    [InlineData(MembershipStatus.Rejected, true)]
    [InlineData(MembershipStatus.Left, true)]
    [InlineData(MembershipStatus.Active, false)]
    public async Task Joining_again_after_history_makes_a_new_row(MembershipStatus old, bool allowed)
    {
        var (gym, code) = await SeedGymAsync(requiresApproval: true);
        var user = await SeedUserAsync();
        await using (var db = SeedDb())
        {
            db.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = user.Id, WorkspaceId = gym.Id, RoleId = GymRoles.MemberId, Status = old,
                IsActive = false, JoinedAt = DateTimeOffset.UtcNow.AddDays(-5),
            });
            await db.SaveChangesAsync();
        }

        await using var ctx = As(user.Id, user.Email!);
        var result = await ctx.Sender.Send(new JoinGymByCodeCommand(code));

        Assert.Equal(allowed, result.IsSuccess);
        if (!allowed) Assert.Equal("Gym.AlreadyMember", result.Error.Code);
        await using var verify = SeedDb();
        var rows = await verify.WorkspaceMemberships.Where(m => m.UserId == user.Id && m.WorkspaceId == gym.Id).ToListAsync();
        Assert.Equal(allowed ? 2 : 1, rows.Count);
        Assert.Equal(1, rows.Count(m => m.Status is MembershipStatus.Pending or MembershipStatus.Active));
    }

    /// <summary>A person already waiting who joins again gets 200 Pending, the same row, the same request date, and no second log entry.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Joining_while_waiting_is_pending_again_and_changes_nothing(bool approvalStillOn)
    {
        var (gym, code) = await SeedGymAsync(requiresApproval: true);
        var user = await SeedUserAsync();
        await using (var first = As(user.Id, user.Email!))
            Assert.True((await first.Sender.Send(new JoinGymByCodeCommand(code))).IsSuccess);
        Guid rowId; DateTimeOffset joinedAt;
        await using (var db = SeedDb())
        {
            var row = await db.WorkspaceMemberships.SingleAsync(m => m.UserId == user.Id && m.WorkspaceId == gym.Id);
            rowId = row.Id; joinedAt = row.JoinedAt;
        }
        var logsBefore = await CountJoinLogsAsync(gym.Id);

        if (!approvalStillOn)
        {
            var scope = Bypassed(out var release);
            using (release)
            await using (var db = TenantDb(scope))
            {
                (await db.GymSettings.SingleAsync(g => g.WorkspaceId == gym.Id)).JoinRequiresApproval = false;
                await db.SaveChangesAsync();
            }
        }

        await using var ctx = As(user.Id, user.Email!);
        var again = await ctx.Sender.Send(new JoinGymByCodeCommand(code));

        Assert.True(again.IsSuccess);
        Assert.Equal(gym.Id, again.Value!.GymId);
        Assert.Equal(Core.Application.Features.Gyms.Contracts.GymMemberStatus.Pending, again.Value.Status);
        await using var verify = SeedDb();
        var rows = await verify.WorkspaceMemberships.Where(m => m.UserId == user.Id && m.WorkspaceId == gym.Id).ToListAsync();
        var only = Assert.Single(rows);
        Assert.Equal(rowId, only.Id);
        Assert.Equal(joinedAt, only.JoinedAt);
        Assert.Equal(MembershipStatus.Pending, only.Status);
        Assert.Equal(logsBefore, await CountJoinLogsAsync(gym.Id));
    }

    private async Task<int> CountJoinLogsAsync(Guid gymId)
    {
        await using var db = SeedDb();
        return await db.ActivityLogs.CountAsync(a => a.EntityId == gymId && a.Action == "Joined");
    }

    /// <summary>Two joins at once, approval on: both get 200 Pending and one row exists.</summary>
    [Fact]
    public async Task Two_parallel_joins_with_approval_on_both_answer_pending()
    {
        var (gym, code) = await SeedGymAsync(requiresApproval: true);
        var user = await SeedUserAsync();

        var results = await Task.WhenAll(JoinOnceAsync(user, code), JoinOnceAsync(user, code), JoinOnceAsync(user, code));

        Assert.All(results, r =>
        {
            Assert.True(r.IsSuccess);
            Assert.Equal(Core.Application.Features.Gyms.Contracts.GymMemberStatus.Pending, r.Value!.Status);
        });
        await using var verify = SeedDb();
        Assert.Equal(1, await verify.WorkspaceMemberships.CountAsync(m => m.UserId == user.Id && m.WorkspaceId == gym.Id));
    }

    /// <summary>Two joins at once, approval off: exactly one wins (Active), the others are 409 Gym.AlreadyMember, one row exists.</summary>
    [Fact]
    public async Task Two_parallel_joins_with_approval_off_have_one_winner()
    {
        var (gym, code) = await SeedGymAsync(requiresApproval: false);
        var user = await SeedUserAsync();

        var results = await Task.WhenAll(JoinOnceAsync(user, code), JoinOnceAsync(user, code), JoinOnceAsync(user, code));

        Assert.Equal(1, results.Count(r => r.IsSuccess));
        Assert.All(results.Where(r => !r.IsSuccess), r => Assert.Equal("Gym.AlreadyMember", r.Error.Code));
        await using var verify = SeedDb();
        Assert.Equal(1, await verify.WorkspaceMemberships.CountAsync(m => m.UserId == user.Id && m.WorkspaceId == gym.Id));
    }

    private async Task<Core.Application.Common.Result<Core.Application.Features.Gyms.Contracts.JoinGymResult>> JoinOnceAsync(User user, string code)
    {
        await using var ctx = As(user.Id, user.Email!);
        return await ctx.Sender.Send(new JoinGymByCodeCommand(code));
    }
}
