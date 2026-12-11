using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Features.Roles.Commands.AssignRolePermissions;
using Core.Application.Features.Roles.Commands.CreateRole;
using Core.Application.Features.Roles.Commands.UpdateRole;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Core.Test;

/// <summary>
/// The <c>GymPolicies.AdminsCanManageRoles</c> switch. The seeded Admin role no longer holds roles.manage, so a gym
/// admin can create and edit roles and assign their permissions only while the platform admin has turned the switch on
/// for that gym (default off). A platform admin is never refused.
/// </summary>
[Collection("Integration")]
public sealed class RoleManagementPolicyTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private async Task<(Workspace Workspace, User User)> SeedAsync(Guid roleId, bool platformAdmin = false)
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"P-{Uid()}" };
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"p-{Uid()}@test.local", FirstName = "Test", PasswordHash = "x", IsPlatformAdmin = platformAdmin,
            LastWorkspaceId = workspace.Id, IsActive = true,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = id, WorkspaceId = workspace.Id, RoleId = roleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
        return (workspace, user);
    }

    private async Task<Role> SeedCustomRoleAsync(Guid workspaceId)
    {
        var role = new Role { Id = Guid.NewGuid(), Name = $"Custom-{Uid()}", Level = 3, WorkspaceId = workspaceId };
        await using var db = SeedDb();
        db.Roles.Add(role);
        await db.SaveChangesAsync();
        return role;
    }

    /// <summary>With no GymPolicies row (the default) a gym admin is refused on create, edit and permission assignment with a stable code.</summary>
    [Fact]
    public async Task Admin_is_refused_when_the_switch_was_never_set()
    {
        var (workspace, admin) = await SeedAsync(AdminRoleId);
        var role = await SeedCustomRoleAsync(workspace.Id);

        await using var ctx = As(admin.Id, admin.Email);
        var create = await ctx.Sender.Send(new CreateRoleCommand($"R-{Uid()}", null, 3, workspace.Id, []));
        var update = await ctx.Sender.Send(new UpdateRoleCommand(role.Id, "Renamed", null, 3, workspace.Id));
        var assign = await ctx.Sender.Send(new AssignRolePermissionsCommand(role.Id, ["users.read"]));

        Assert.False(create.IsSuccess);
        Assert.False(update.IsSuccess);
        Assert.False(assign.IsSuccess);
        foreach (var error in new[] { create.Error, update.Error, assign.Error })
        {
            Assert.Equal(RoleManagementGuard.DisabledCode, error.Code);
            Assert.Equal(ErrorType.Forbidden, error.Type);
        }
    }

    /// <summary>A GymPolicies row with the switch explicitly off refuses the same way.</summary>
    [Fact]
    public async Task Admin_is_refused_when_the_switch_is_off()
    {
        var (workspace, admin) = await SeedAsync(AdminRoleId);
        await SetAdminsCanManageRolesAsync(workspace.Id, false);

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new CreateRoleCommand($"R-{Uid()}", null, 3, workspace.Id, []));

        Assert.False(result.IsSuccess);
        Assert.Equal(RoleManagementGuard.DisabledCode, result.Error.Code);
    }

    /// <summary>With the switch on, a gym admin can create a role, edit it and assign it permissions they hold, without holding roles.manage.</summary>
    [Fact]
    public async Task Admin_is_allowed_when_the_switch_is_on()
    {
        var (workspace, admin) = await SeedAsync(AdminRoleId);
        await SetAdminsCanManageRolesAsync(workspace.Id, true);

        await using var ctx = As(admin.Id, admin.Email);
        var create = await ctx.Sender.Send(new CreateRoleCommand($"R-{Uid()}", null, 3, workspace.Id, []));
        Assert.True(create.IsSuccess, create.IsSuccess ? "" : create.Error.Message);

        var update = await ctx.Sender.Send(new UpdateRoleCommand(create.Value, "Renamed", null, 3, workspace.Id));
        var assign = await ctx.Sender.Send(new AssignRolePermissionsCommand(create.Value, ["users.read"]));

        Assert.True(update.IsSuccess, update.IsSuccess ? "" : update.Error.Message);
        Assert.True(assign.IsSuccess, assign.IsSuccess ? "" : assign.Error.Message);
    }

    /// <summary>A platform admin is never refused, whatever the switch says (no row, and an explicit off row).</summary>
    [Fact]
    public async Task Platform_admin_is_always_allowed()
    {
        var (workspace, sa) = await SeedAsync(AdminRoleId, platformAdmin: true);

        await using (var ctx = As(sa.Id, sa.Email))
        {
            var noRow = await ctx.Sender.Send(new CreateRoleCommand($"R-{Uid()}", null, 3, workspace.Id, []));
            Assert.True(noRow.IsSuccess, noRow.IsSuccess ? "" : noRow.Error.Message);
        }

        await SetAdminsCanManageRolesAsync(workspace.Id, false);
        await using (var ctx = As(sa.Id, sa.Email))
        {
            var off = await ctx.Sender.Send(new CreateRoleCommand($"R-{Uid()}", null, 3, workspace.Id, []));
            Assert.True(off.IsSuccess, off.IsSuccess ? "" : off.Error.Message);
        }
    }

    /// <summary>The switch is per gym: turning it on for one gym does not open the role management of another gym.</summary>
    [Fact]
    public async Task Switch_applies_to_one_gym_only()
    {
        var (workspaceA, adminA) = await SeedAsync(AdminRoleId);
        var (workspaceB, adminB) = await SeedAsync(AdminRoleId);
        await SetAdminsCanManageRolesAsync(workspaceA.Id, true);

        await using var ctxA = As(adminA.Id, adminA.Email);
        await using var ctxB = As(adminB.Id, adminB.Email);
        var inA = await ctxA.Sender.Send(new CreateRoleCommand($"R-{Uid()}", null, 3, workspaceA.Id, []));
        var inB = await ctxB.Sender.Send(new CreateRoleCommand($"R-{Uid()}", null, 3, workspaceB.Id, []));

        Assert.True(inA.IsSuccess);
        Assert.False(inB.IsSuccess);
        Assert.Equal(RoleManagementGuard.DisabledCode, inB.Error.Code);
    }

    /// <summary>With the switch on, a plain member (neither gym admin nor holder of roles.manage) is still refused.</summary>
    [Fact]
    public async Task Member_is_refused_even_when_the_switch_is_on()
    {
        var (workspace, member) = await SeedAsync(GymRoles.MemberId);
        await SetAdminsCanManageRolesAsync(workspace.Id, true);

        await using var ctx = As(member.Id, member.Email);
        var result = await ctx.Sender.Send(new CreateRoleCommand($"R-{Uid()}", null, 5, workspace.Id, []));

        Assert.False(result.IsSuccess);
        Assert.Equal(RoleManagementGuard.NotAllowedCode, result.Error.Code);
        Assert.Equal(ErrorType.Forbidden, result.Error.Type);
    }

    /// <summary>The switch defaults to off: a new GymPolicies row and the entity default are both false.</summary>
    [Fact]
    public async Task Default_of_the_switch_is_off()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"P-{Uid()}" };
        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        await db.SaveChangesAsync();
        await db.Database.ExecuteSqlRawAsync("INSERT INTO \"GymPolicies\" (\"WorkspaceId\") VALUES ({0})", workspace.Id);

        await using var read = SeedDb();
        var policies = await read.GymPolicies.IgnoreQueryFilters().SingleAsync(p => p.WorkspaceId == workspace.Id);
        Assert.False(policies.AdminsCanManageRoles);
        Assert.False(new GymPolicies().AdminsCanManageRoles);
    }
}
