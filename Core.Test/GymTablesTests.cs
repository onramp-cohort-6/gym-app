using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Infrastructure.Persistence;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// The gym identity tables (GymSettings, GymPolicies, MemberProfiles) on the real CoreDbContext: defaults,
/// the global tenancy filter, and the membership columns added for leaving a gym.
/// </summary>
[Collection("Integration")]
public sealed class GymTablesTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private CoreDbContext Db(TenantScope scope)
        => new(new DbContextOptionsBuilder<CoreDbContext>().UseNpgsql(pg.ConnectionString).Options, scope);

    private static TenantScope NewScope() => new(NullLogger<TenantScope>.Instance);

    private static GymSettings Settings(Guid workspaceId) => new()
    {
        WorkspaceId = workspaceId,
        JoinCode = "JC" + Guid.NewGuid().ToString("N")[..10].ToUpperInvariant(),
        CheckInQrToken = Guid.NewGuid().ToString("N"),
    };

    /// <summary>A new GymSettings row gets the documented defaults, and GymPolicies starts with every switch off.</summary>
    [Fact]
    public async Task Defaults_are_applied()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"g-{Uid()}" };
        await using var seed = SeedDb();
        seed.Workspaces.Add(workspace);
        await seed.SaveChangesAsync();

        var scope = NewScope();
        scope.UseWorkspace(workspace.Id);
        await using (var db = Db(scope))
        {
            db.GymSettings.Add(Settings(workspace.Id));
            db.GymPolicies.Add(new GymPolicies { WorkspaceId = workspace.Id });
            await db.SaveChangesAsync();
        }

        await using var read = Db(scope);
        var settings = await read.GymSettings.SingleAsync();
        Assert.Equal(150, settings.CheckInRadiusMeters);
        Assert.Equal(14, settings.DeclineWaitDays);
        Assert.Equal(7, settings.PartnerRequestExpiryDays);
        Assert.True(settings.JoinCodeActive);

        var policies = await read.GymPolicies.SingleAsync();
        Assert.False(policies.AdminsCanManageRoles || policies.MembersSeeSameLevel || policies.MembersSeeHigherLevel || policies.MembersSeeLowerLevel);
    }

    /// <summary>A context scoped to gym A cannot read the settings or profiles of gym B (cross-gym isolation by the global filter).</summary>
    [Fact]
    public async Task Another_gyms_rows_are_invisible()
    {
        var gymA = new Workspace { Id = Guid.NewGuid(), Name = $"a-{Uid()}" };
        var gymB = new Workspace { Id = Guid.NewGuid(), Name = $"b-{Uid()}" };
        var user = new User { Id = Guid.NewGuid(), Email = $"u-{Uid()}@test.local", PasswordHash = "x", IsActive = true };
        var membershipB = new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = user.Id, WorkspaceId = gymB.Id, RoleId = UserRoleId,
            IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        };

        await using (var seed = SeedDb())
        {
            seed.Workspaces.AddRange(gymA, gymB);
            seed.Users.Add(user);
            seed.WorkspaceMemberships.Add(membershipB);
            await seed.SaveChangesAsync();
        }

        var setup = NewScope();
        using (setup.Bypass("test seed of two gyms"))
        await using (var db = Db(setup))
        {
            db.GymSettings.AddRange(Settings(gymA.Id), Settings(gymB.Id));
            db.MemberProfiles.Add(new MemberProfile { WorkspaceMembershipId = membershipB.Id, WorkspaceId = gymB.Id });
            await db.SaveChangesAsync();
        }

        var scopeA = NewScope();
        scopeA.UseWorkspace(gymA.Id);
        await using var asA = Db(scopeA);

        Assert.Equal([gymA.Id], await asA.GymSettings.Select(s => s.WorkspaceId).ToListAsync());
        Assert.Empty(await asA.MemberProfiles.ToListAsync());

        var noScope = Db(NewScope());
        Assert.Empty(await noScope.GymSettings.ToListAsync());
    }

    /// <summary>The membership columns for leaving a gym start empty and false.</summary>
    [Fact]
    public async Task New_membership_has_empty_leaving_columns()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"m-{Uid()}" };
        var user = new User { Id = Guid.NewGuid(), Email = $"m-{Uid()}@test.local", PasswordHash = "x", IsActive = true };
        var membership = new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = user.Id, WorkspaceId = workspace.Id, RoleId = UserRoleId,
            IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        };
        await using (var seed = SeedDb())
        {
            seed.Workspaces.Add(workspace);
            seed.Users.Add(user);
            seed.WorkspaceMemberships.Add(membership);
            await seed.SaveChangesAsync();
        }

        await using var read = SeedDb();
        var row = await read.WorkspaceMemberships.SingleAsync(m => m.Id == membership.Id);
        Assert.Null(row.LeftAt);
        Assert.Null(row.ContentHiddenAt);
        Assert.False(row.HideRequestedByMember);
        Assert.False(row.HideRequestedByGym);
    }

    /// <summary>A new member profile has both notification switches on (ER v4.2: <c>PushEnabled</c> and <c>InAppEnabled</c> default true).</summary>
    [Fact]
    public async Task New_member_profile_has_both_notification_switches_on()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"n-{Uid()}" };
        var user = new User { Id = Guid.NewGuid(), Email = $"n-{Uid()}@test.local", PasswordHash = "x", IsActive = true };
        var membership = new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = user.Id, WorkspaceId = workspace.Id, RoleId = UserRoleId,
            IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        };
        await using (var seed = SeedDb())
        {
            seed.Workspaces.Add(workspace);
            seed.Users.Add(user);
            seed.WorkspaceMemberships.Add(membership);
            await seed.SaveChangesAsync();
        }

        var scope = NewScope();
        scope.UseWorkspace(workspace.Id);
        await using (var db = Db(scope))
        {
            db.MemberProfiles.Add(new MemberProfile { WorkspaceMembershipId = membership.Id, WorkspaceId = workspace.Id });
            await db.SaveChangesAsync();
        }

        await using var read = Db(scope);
        var profile = await read.MemberProfiles.SingleAsync();
        Assert.True(profile.PushEnabled);
        Assert.True(profile.InAppEnabled);
    }
}
