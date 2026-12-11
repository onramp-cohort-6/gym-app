using Core.Application.Features.Roles.Commands.AssignRolePermissions;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Integration tests for the permission delegation rule:
/// "You can only assign permissions that you already hold."
///
/// The seeded Admin role holds the whole catalog, so the "caller lacks a permission"
/// cases use a custom Level-2 role holding only <see cref="LimitedPermissions"/>.
///
/// Tests target <c>AssignRolePermissionsCommand</c> which enforces the delegation
/// check before updating the role's permission set.
/// </summary>
[Collection("Integration")]
public sealed class PermissionDelegationTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    /// <summary>
    /// A member cannot assign <c>users.delete</c> because their role does not hold it.
    /// The handler compares the requested permission set against the caller's owned permissions
    /// and returns <c>Roles.PermissionDelegation</c> when any requested permission is absent.
    /// This prevents privilege escalation via permission assignment.
    /// </summary>
    [Fact]
    public async Task Member_cannot_assign_permission_they_do_not_hold()
    {
        var (_, caller, targetRole) = await SeedLimitedCallerWithTargetRoleAsync();

        await EnableRoleManagementForAsync(caller.Id);

        await using var ctx = As(caller.Id, caller.Email);
        // users.delete is NOT held by the caller's role — delegation violation
        var result = await ctx.Sender.Send(
            new AssignRolePermissionsCommand(targetRole.Id, ["users.delete"]));

        Assert.False(result.IsSuccess);
        Assert.Equal("Roles.PermissionDelegation", result.Error.Code);
    }

    /// <summary>
    /// A member can assign <c>users.read</c> because their role holds it.
    /// The delegation check passes and the role's permission set is updated.
    /// This is the happy path for standard permission assignment.
    /// </summary>
    [Fact]
    public async Task Member_can_assign_permission_they_hold()
    {
        var (_, caller, targetRole) = await SeedLimitedCallerWithTargetRoleAsync();

        await EnableRoleManagementForAsync(caller.Id);

        await using var ctx = As(caller.Id, caller.Email);
        // users.read IS held by the caller's role → allowed
        var result = await ctx.Sender.Send(
            new AssignRolePermissionsCommand(targetRole.Id, ["users.read"]));

        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error.Message}");
    }

    /// <summary>
    /// Assigning a batch of multiple permissions that the caller holds must succeed.
    /// The delegation check iterates all requested permissions; if every one is in the
    /// caller's permission set, the entire batch is applied atomically.
    /// </summary>
    [Fact]
    public async Task Member_can_assign_multiple_permissions_they_hold()
    {
        var (_, caller, targetRole) = await SeedLimitedCallerWithTargetRoleAsync();

        await EnableRoleManagementForAsync(caller.Id);

        await using var ctx = As(caller.Id, caller.Email);
        var result = await ctx.Sender.Send(
            new AssignRolePermissionsCommand(targetRole.Id, [.. LimitedPermissions]));

        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error.Message}");
    }

    /// <summary>
    /// When a batch contains even one permission the caller does not hold, the entire
    /// request must fail with <c>Roles.PermissionDelegation</c>. Partial success is not
    /// allowed — either all permissions pass the delegation check or none are applied.
    /// Here <c>users.read</c> (held) + <c>users.delete</c> (not held) causes rejection.
    /// </summary>
    [Fact]
    public async Task Member_cannot_assign_mix_of_held_and_not_held_permissions()
    {
        var (_, caller, targetRole) = await SeedLimitedCallerWithTargetRoleAsync();

        await EnableRoleManagementForAsync(caller.Id);

        await using var ctx = As(caller.Id, caller.Email);
        // users.read (held) + users.delete (NOT held) — the whole batch must fail
        var result = await ctx.Sender.Send(
            new AssignRolePermissionsCommand(targetRole.Id,
            [
                "users.read",
                "users.delete"
            ]));

        Assert.False(result.IsSuccess);
        Assert.Equal("Roles.PermissionDelegation", result.Error.Code);
    }

    /// <summary>
    /// An Admin from WorkspaceA cannot modify permissions on a role that belongs to WorkspaceB.
    /// The handler compares the target role's <c>WorkspaceId</c> to the caller's session
    /// workspace inside the non-platform-admin guard and returns <c>Roles.OutOfScope</c>
    /// (or <c>Roles.NotFound</c> depending on visibility).
    /// Either outcome is acceptable — the important invariant is that the command does not succeed.
    /// </summary>
    [Fact]
    public async Task Admin_cannot_assign_permissions_to_role_outside_their_workspace()
    {
        var workspaceA = new Workspace { Id = Guid.NewGuid(), Name = $"A-{Uid()}" };
        var workspaceB = new Workspace { Id = Guid.NewGuid(), Name = $"B-{Uid()}" };
        var adminId = Guid.NewGuid();
        var admin = new User
        {
            Id = adminId, Email = $"adm-{Uid()}@test.local", FirstName = "Admin",
            PasswordHash = "x", LastWorkspaceId = workspaceA.Id, IsActive = true,
            Mfa = new MfaSettings { UserId = adminId },
            Notifications = new NotificationSettings { UserId = adminId }
        };
        // Role in WorkspaceB — admin cannot manage it
        var roleInB = new Role
        {
            Id = Guid.NewGuid(), Name = $"R-{Uid()}", Level = 3, WorkspaceId = workspaceB.Id
        };

        await using var db = SeedDb();
        db.Workspaces.AddRange(workspaceA, workspaceB);
        db.Users.Add(admin);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = adminId, WorkspaceId = admin.LastWorkspaceId!.Value,
            RoleId = AdminRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        db.Roles.Add(roleInB);
        await db.SaveChangesAsync();

        await EnableRoleManagementForAsync(admin.Id);

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(
            new AssignRolePermissionsCommand(roleInB.Id, ["roles.manage"]));

        Assert.False(result.IsSuccess);
        // Out-of-scope or not-found — either way, not success
        Assert.True(
            result.Error.Code is "Roles.OutOfScope" or "Roles.NotFound",
            $"Unexpected error code: {result.Error.Code}");
    }

    /// <summary>
    /// An unauthenticated caller must be rejected immediately.
    /// <c>CallerContextService.GetAsync()</c> throws <c>UnauthorizedAccessException</c>
    /// when no user is set in <c>ICurrentUserService</c>, and the handler maps this to
    /// <c>Auth.Unauthorized</c> before any role lookup or delegation check occurs.
    /// </summary>
    [Fact]
    public async Task Anonymous_assign_permissions_returns_unauthorized()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"T-{Uid()}" };
        var role = new Role { Id = Guid.NewGuid(), Name = $"R-{Uid()}", Level = 3, WorkspaceId = workspace.Id };

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Roles.Add(role);
        await db.SaveChangesAsync();

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(
            new AssignRolePermissionsCommand(role.Id, ["roles.manage"]));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.Unauthorized", result.Error.Code);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    /// <summary>
    /// The permission subset carried by the limited caller's role — everything it may
    /// delegate, and nothing more.
    /// </summary>
    private static readonly string[] LimitedPermissions = ["roles.manage", "users.read", "users.create"];

    /// <summary>
    /// Seeds a workspace, a caller whose membership carries a custom Level-2 role holding
    /// only <see cref="LimitedPermissions"/>, and a Level-3 target role in the same
    /// workspace the caller is allowed to manage.
    /// </summary>
    private async Task<(Workspace, User, Role)> SeedLimitedCallerWithTargetRoleAsync()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"T-{Uid()}" };
        var callerId = Guid.NewGuid();
        var caller = new User
        {
            Id = callerId, Email = $"member-{Uid()}@test.local", FirstName = "Member",
            PasswordHash = "x", LastWorkspaceId = workspace.Id, IsActive = true,
            Mfa = new MfaSettings { UserId = callerId },
            Notifications = new NotificationSettings { UserId = callerId }
        };
        var limitedRole = new Role
        {
            Id = Guid.NewGuid(), Name = $"Limited-{Uid()}", Level = 2, WorkspaceId = workspace.Id
        };
        // Level 3 > caller's Level 2 — caller is allowed to manage this role
        var targetRole = new Role
        {
            Id = Guid.NewGuid(), Name = $"Custom-{Uid()}", Level = 3, WorkspaceId = workspace.Id
        };

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.Add(caller);
        db.Roles.AddRange(limitedRole, targetRole);
        db.RolePermissions.AddRange(db.Permissions
            .Where(p => LimitedPermissions.Contains(p.Name))
            .Select(p => new RolePermission { RoleId = limitedRole.Id, PermissionId = p.Id }));
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = callerId, WorkspaceId = workspace.Id,
            RoleId = limitedRole.Id, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();

        return (workspace, caller, targetRole);
    }
}
