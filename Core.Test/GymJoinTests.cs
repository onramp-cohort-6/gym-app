using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Core.Application.Features.Gyms.Commands.JoinGymByCode;
using Core.Application.Features.Gyms.Commands.RegenerateJoinCode;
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

    private async Task<(Workspace Gym, string Code)> SeedGymAsync(bool active = true, string? timeZone = "Asia/Riyadh")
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
                WorkspaceId = gym.Id, JoinCode = code, JoinCodeActive = active, CheckInQrToken = Guid.NewGuid().ToString("N"),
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

    /// <summary>A valid code adds an active membership (with a profile carrying the gym id) and the code is accepted in any letter case.</summary>
    [Fact]
    public async Task Join_with_valid_code_creates_membership_and_profile()
    {
        var (gym, code) = await SeedGymAsync();
        var user = await SeedUserAsync();

        await using var ctx = As(user.Id, user.Email!);
        var result = await ctx.Sender.Send(new JoinGymByCodeCommand("  " + code.ToLowerInvariant() + " "));

        Assert.True(result.IsSuccess);
        Assert.Equal(gym.Id, result.Value);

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
}
