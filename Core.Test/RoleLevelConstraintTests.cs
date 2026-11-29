using Microsoft.EntityFrameworkCore;
using Core.Application.Features.Users.Commands.CreateUser;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Integration tests for user-creation privileges, post-A4.
///
/// Old model (pre-A4): "You can only assign a role with a higher Level number than your own" —
/// a workspace Admin could create users in their workspace but not peers.
/// New model: <c>POST /users</c> is platform-admin only. A workspace Admin cannot create
/// accounts at all (<c>Users.PlatformAdminOnly</c>); a platform admin may assign any role
/// to the new account, as long as the role is global or belongs to the target workspace.
/// </summary>
[Collection("Integration")]
public sealed class RoleLevelConstraintTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    /// <summary>
    /// Post-A4 a workspace Admin cannot create a user at all — even with a harmless User
    /// role. The platform-admin gate fires before any role-level comparison.
    /// </summary>
    [Fact]
    public async Task Admin_create_user_returns_platform_admin_only()
    {
        var (workspace, admin) = await SeedAdminInWorkspaceAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(
            new CreateUserCommand($"new-{Uid()}@test.local", "P@ssw0rd1234!", "New", null, UserRoleId, workspace.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal("Users.ForceAddNotAllowed", result.Error.Code);
    }

    /// <summary>
    /// A workspace Admin cannot sneak in a higher-privileged role either — same gate:
    /// <c>Users.PlatformAdminOnly</c> regardless of the requested role level.
    /// </summary>
    [Fact]
    public async Task Admin_create_user_with_higher_privileged_role_still_blocked()
    {
        var (workspace, admin) = await SeedAdminInWorkspaceAsync();

        var highPrivRole = new Role
        {
            Id = Guid.NewGuid(),
            Name = $"HiPriv-{Uid()}",
            Level = 0,
            WorkspaceId = null
        };

        await using var db = SeedDb();
        db.Roles.Add(highPrivRole);
        await db.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(
            new CreateUserCommand($"new-{Uid()}@test.local", "P@ssw0rd1234!", "New", null, highPrivRole.Id, workspace.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal("Users.ForceAddNotAllowed", result.Error.Code);
    }

    /// <summary>
    /// A platform admin CAN assign any role level — including the Admin role itself.
    /// The level constraint died with workspace-admin creation rights; the real checks
    /// are now "role exists" and "role is global or belongs to that workspace".
    /// </summary>
    [Fact]
    public async Task PlatformAdmin_can_assign_any_role_level()
    {
        var (workspace, admin) = await SeedAdminInWorkspaceAsync();

        await using var db0 = SeedDb();
        var row = await db0.Users.FindAsync(admin.Id);
        row!.IsPlatformAdmin = true;
        await db0.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(
            new CreateUserCommand($"new-{Uid()}@test.local", "P@ssw0rd1234!", "New", null, AdminRoleId, workspace.Id));

        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error.Message}");

        await using var db = SeedDb();
        var membership = await db.WorkspaceMemberships
            .FirstOrDefaultAsync(m => m.UserId == result.Value && m.WorkspaceId == workspace.Id);
        Assert.NotNull(membership);
        Assert.Equal(AdminRoleId, membership.RoleId);
    }

    /// <summary>
    /// A platform admin can assign a workspace-scoped custom role — the role's WorkspaceId
    /// matches the target workspace, so <c>Users.RoleWorkspaceMismatch</c> does not fire.
    /// </summary>
    [Fact]
    public async Task PlatformAdmin_can_assign_workspace_custom_role()
    {
        var (workspace, admin) = await SeedAdminInWorkspaceAsync();

        var customRole = new Role
        {
            Id = Guid.NewGuid(),
            Name = $"Custom-{Uid()}",
            Level = 5,
            WorkspaceId = workspace.Id
        };

        await using var db0 = SeedDb();
        db0.Roles.Add(customRole);
        var row = await db0.Users.FindAsync(admin.Id);
        row!.IsPlatformAdmin = true;
        await db0.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(
            new CreateUserCommand($"new-{Uid()}@test.local", "P@ssw0rd1234!", "New", null, customRole.Id, workspace.Id));

        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error.Message}");
    }

    /// <summary>
    /// A role belonging to workspace B cannot be assigned to a user created in workspace A —
    /// <c>Users.RoleWorkspaceMismatch</c> guards even a platform admin caller.
    /// </summary>
    [Fact]
    public async Task PlatformAdmin_cannot_assign_role_of_other_workspace()
    {
        var workspaceA = new Workspace { Id = Guid.NewGuid(), Name = $"A-{Uid()}" };
        var workspaceB = new Workspace { Id = Guid.NewGuid(), Name = $"B-{Uid()}" };
        var roleInB = new Role { Id = Guid.NewGuid(), Name = $"R-{Uid()}", Level = 3, WorkspaceId = workspaceB.Id };

        var superAdminId = Guid.NewGuid();
        var superAdmin = new User
        {
            Id = superAdminId, Email = $"sa-{Uid()}@test.local", FirstName = "SA",
            PasswordHash = "x", IsPlatformAdmin = true, IsActive = true,
            Mfa = new MfaSettings { UserId = superAdminId },
            Notifications = new NotificationSettings { UserId = superAdminId },
        };

        await using var db = SeedDb();
        db.Workspaces.AddRange(workspaceA, workspaceB);
        db.Users.Add(superAdmin);
        db.Roles.Add(roleInB);
        await db.SaveChangesAsync();

        await using var ctx = As(superAdmin.Id, superAdmin.Email);
        var result = await ctx.Sender.Send(
            new CreateUserCommand($"new-{Uid()}@test.local", "P@ssw0rd1234!", "New", null, roleInB.Id, workspaceA.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal("Users.RoleWorkspaceMismatch", result.Error.Code);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private async Task<(Workspace Workspace, User Admin)> SeedAdminInWorkspaceAsync()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"T-{Uid()}" };
        var adminId = Guid.NewGuid();
        var admin = new User
        {
            Id = adminId, Email = $"adm-{Uid()}@test.local", FirstName = "Admin",
            PasswordHash = "x", LastWorkspaceId = workspace.Id, IsActive = true,
            Mfa = new MfaSettings { UserId = adminId },
            Notifications = new NotificationSettings { UserId = adminId },
        };

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.Add(admin);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = adminId, WorkspaceId = workspace.Id,
            RoleId = AdminRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();

        return (workspace, admin);
    }
}
