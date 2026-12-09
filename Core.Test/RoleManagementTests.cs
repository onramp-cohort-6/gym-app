using Core.Application.Common;
using Core.Application.Features.Roles.Commands.CreateRole;
using Core.Application.Features.Roles.Commands.UpdateRole;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Integration tests for role creation and updates.
///
/// Business rules under test:
/// - Level constraint: caller cannot create/modify a role at or above their own level.
/// - Workspace scoping: non-platform callers can only create roles inside their session workspace.
/// - Permission delegation: caller can only attach permissions they already hold.
/// - Platform admins (<c>IsPlatformAdmin</c>) bypass all workspace and delegation checks.
/// </summary>
[Collection("Integration")]
public sealed class RoleManagementTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    // ── CreateRole ────────────────────────────────────────────────────────────

    /// <summary>
    /// An Admin (Level 1) creating a custom role at Level 3 in their own workspace passes all
    /// business rule checks: the requested level (3) is greater than the caller's level (1),
    /// the workspace is within the caller's scope, and no permissions are being delegated.
    /// The result must be a non-empty Guid for the new role.
    /// </summary>
    [Fact]
    public async Task Admin_can_create_role_in_own_workspace()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"T-{Uid()}" };
        var admin  = MakeUser(AdminRoleId, workspace.Id);

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.Add(admin);
        await db.SaveChangesAsync();

        await EnableRoleManagementForAsync(admin.Id);

        await using var ctx = As(admin.Id, admin.Email);
        // Level 3 > Admin level 1 — allowed
        var result = await ctx.Sender.Send(
            new CreateRoleCommand($"Role-{Uid()}", null, 3, workspace.Id, []));

        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error.Message}");
        Assert.NotEqual(Guid.Empty, result.Value);
    }

    /// <summary>
    /// A platform admin (<c>IsPlatformAdmin</c>) bypasses all workspace and permission
    /// delegation checks. Creating a global role (<c>WorkspaceId = null</c>) at Level 1 is
    /// allowed because no level, scope, or delegation constraints apply to platform-admin
    /// callers. A global role is shared across all workspaces and can be assigned system-wide.
    /// </summary>
    [Fact]
    public async Task SuperAdmin_can_create_global_role_without_workspace()
    {
        var sa = MakeUser(SuperAdminRoleId, null);

        await using var db = SeedDb();
        db.Users.Add(sa);
        await db.SaveChangesAsync();

        await using var ctx = As(sa.Id, sa.Email);
        // Platform admin bypasses the level check; WorkspaceId = null for global role
        var result = await ctx.Sender.Send(
            new CreateRoleCommand($"Global-{Uid()}", null, 1, null, []));

        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error.Message}");
    }

    /// <summary>
    /// Without authentication, <c>CallerContextService.GetAsync()</c> throws
    /// <c>UnauthorizedAccessException</c> and the handler returns <c>Auth.Unauthorized</c>
    /// immediately before any business logic runs. No role is created.
    /// </summary>
    [Fact]
    public async Task CreateRole_unauthenticated_returns_unauthorized()
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(
            new CreateRoleCommand($"Role-{Uid()}", null, 3, Guid.NewGuid(), []));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.Unauthorized", result.Error.Code);
    }

    /// <summary>
    /// Admin (Level 1) cannot create a role at level 1 (same privilege) or level 0
    /// (reserved — the Level-0 tier was retired with the platform role split). The handler
    /// compares <c>requestedLevel &lt;= caller.RoleLevel</c> and returns
    /// <c>Roles.LevelTooHigh</c> when the check fails. Both boundary cases are tested by this
    /// Theory.
    /// </summary>
    [Theory]
    [InlineData(1)]   // same as Admin level
    [InlineData(0)]   // above Admin level (SuperAdmin territory)
    public async Task Admin_cannot_create_role_at_or_above_own_level(int requestedLevel)
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"T-{Uid()}" };
        var admin  = MakeUser(AdminRoleId, workspace.Id);

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.Add(admin);
        await db.SaveChangesAsync();

        await EnableRoleManagementForAsync(admin.Id);

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(
            new CreateRoleCommand($"Role-{Uid()}", null, requestedLevel, workspace.Id, []));

        Assert.False(result.IsSuccess);
        Assert.Equal("Roles.LevelTooHigh", result.Error.Code);
    }

    /// <summary>
    /// Every authenticated caller has a session workspace now (batch A2) — the old
    /// <c>Workspaces.MissingWorkspace</c> state can't occur. The equivalent denial: an admin whose
    /// only workspace is their auto-provisioned Personal one cannot create a role in a
    /// workspace that isn't theirs — the scope check rejects with <c>Roles.OutOfScope</c>.
    /// </summary>
    [Fact]
    public async Task Admin_cannot_create_role_outside_own_workspace()
    {
        var admin = MakeUser(AdminRoleId, null);   // session lands in auto-provisioned Personal workspace

        await using var db = SeedDb();
        db.Users.Add(admin);
        await db.SaveChangesAsync();

        await EnableRoleManagementForAsync(admin.Id);

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(
            new CreateRoleCommand($"Role-{Uid()}", null, 3, Guid.NewGuid(), []));

        Assert.False(result.IsSuccess);
        Assert.Equal("Roles.OutOfScope", result.Error.Code);
    }

    /// <summary>
    /// Post-A3, a non-platform caller can only create roles in their current workspace —
    /// a null <c>WorkspaceId</c> no longer means "global" for them; the handler forces the
    /// session workspace, so the command succeeds and the role lands in caller.WorkspaceId.
    /// </summary>
    [Fact]
    public async Task Admin_create_role_without_workspace_lands_in_own_workspace()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"T-{Uid()}" };
        var admin  = MakeUser(AdminRoleId, workspace.Id);

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.Add(admin);
        await db.SaveChangesAsync();

        await EnableRoleManagementForAsync(admin.Id);

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(
            new CreateRoleCommand($"Role-{Uid()}", null, 3, null, []));

        Assert.True(result.IsSuccess, result.Error.Message);
        await using var verify = SeedDb();
        var role = await verify.Roles.FindAsync(result.Value);
        Assert.NotNull(role);
        Assert.Equal(workspace.Id, role!.WorkspaceId);
    }

    /// <summary>
    /// An Admin from WorkspaceA requesting <c>WorkspaceId = WorkspaceB.Id</c> must be rejected.
    /// The handler compares the requested workspace to the caller's session workspace —
    /// workspaces are flat, so any mismatch returns <c>Roles.OutOfScope</c>.
    /// This prevents admins from creating roles in workspaces they do not belong to.
    /// </summary>
    [Fact]
    public async Task Admin_cannot_create_role_in_sibling_workspace()
    {
        var workspaceA = new Workspace { Id = Guid.NewGuid(), Name = $"A-{Uid()}" };
        var workspaceB = new Workspace { Id = Guid.NewGuid(), Name = $"B-{Uid()}" };
        var admin   = MakeUser(AdminRoleId, workspaceA.Id);

        await using var db = SeedDb();
        db.Workspaces.AddRange(workspaceA, workspaceB);
        db.Users.Add(admin);
        await db.SaveChangesAsync();

        await EnableRoleManagementForAsync(admin.Id);

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(
            new CreateRoleCommand($"Role-{Uid()}", null, 3, workspaceB.Id, []));

        Assert.False(result.IsSuccess);
        Assert.Equal("Roles.OutOfScope", result.Error.Code);
    }

    /// <summary>
    /// The permission delegation rule prevents privilege escalation: you can only grant
    /// permissions you already hold. The seeded Admin role holds the whole catalog, so
    /// this case uses a member whose Level-2 role holds only a subset — requesting
    /// <c>users.delete</c> (outside the subset) triggers the delegation check and
    /// returns <c>Roles.PermissionDelegation</c>.
    /// </summary>
    [Fact]
    public async Task Member_cannot_create_role_with_permission_they_do_not_hold()
    {
        var (workspace, caller) = await SeedMemberWithLimitedRoleAsync();

        await EnableRoleManagementForAsync(caller.Id);

        await using var ctx = As(caller.Id, caller.Email);
        // The caller's role does not hold users.delete
        var result = await ctx.Sender.Send(
            new CreateRoleCommand($"Role-{Uid()}", null, 3, workspace.Id, ["users.delete"]));

        Assert.False(result.IsSuccess);
        Assert.Equal("Roles.PermissionDelegation", result.Error.Code);
    }

    /// <summary>
    /// <c>users.read</c> is included in the seeded Admin role's permission set (<c>roles.manage</c> no longer is).
    /// Requesting it when creating a new role satisfies the delegation check
    /// (caller holds the permission being assigned), and the command succeeds.
    /// This is the happy path for creating a role with a delegated permission.
    /// </summary>
    [Fact]
    public async Task Admin_can_create_role_with_permission_they_hold()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"T-{Uid()}" };
        var admin  = MakeUser(AdminRoleId, workspace.Id);

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.Add(admin);
        await db.SaveChangesAsync();

        await EnableRoleManagementForAsync(admin.Id);

        await using var ctx = As(admin.Id, admin.Email);
        // users.read IS held by the seeded Admin role
        var result = await ctx.Sender.Send(
            new CreateRoleCommand($"Role-{Uid()}", null, 3, workspace.Id, ["users.read"]));

        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error.Message}");
    }

    // ── UpdateRole ────────────────────────────────────────────────────────────

    /// <summary>
    /// Admin updating a Level-3 custom role (which is below their Level-1 ownership threshold)
    /// in their own workspace passes all checks: the target role is below the caller's level,
    /// and the workspace is in scope. The update must succeed and return <c>Result.Success()</c>.
    /// </summary>
    [Fact]
    public async Task Admin_can_update_role_in_own_workspace()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"T-{Uid()}" };
        var admin  = MakeUser(AdminRoleId, workspace.Id);
        var role   = new Role { Id = Guid.NewGuid(), Name = $"Old-{Uid()}", Level = 3, WorkspaceId = workspace.Id };

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.Add(admin);
        db.Roles.Add(role);
        await db.SaveChangesAsync();

        await EnableRoleManagementForAsync(admin.Id);

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(
            new UpdateRoleCommand(role.Id, $"New-{Uid()}", "updated", 3, workspace.Id));

        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error.Message}");
    }

    /// <summary>
    /// Without authentication, <c>CallerContextService.GetAsync()</c> throws
    /// <c>UnauthorizedAccessException</c> and the handler returns <c>Auth.Unauthorized</c>.
    /// No role is modified. Mirrors the create-unauthenticated test for the update path.
    /// </summary>
    [Fact]
    public async Task UpdateRole_unauthenticated_returns_unauthorized()
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(
            new UpdateRoleCommand(Guid.NewGuid(), "Name", null, 3, Guid.NewGuid()));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.Unauthorized", result.Error.Code);
    }

    /// <summary>
    /// When the requested <c>RoleId</c> does not exist in the database, the repository
    /// returns null and the handler returns <c>Roles.NotFound</c>. This must happen
    /// even before the level/scope checks are evaluated.
    /// </summary>
    [Fact]
    public async Task UpdateRole_not_found_returns_error()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"T-{Uid()}" };
        var admin  = MakeUser(AdminRoleId, workspace.Id);

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.Add(admin);
        await db.SaveChangesAsync();

        await EnableRoleManagementForAsync(admin.Id);

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(
            new UpdateRoleCommand(Guid.NewGuid(), "Name", null, 3, workspace.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal("Roles.NotFound", result.Error.Code);
    }

    /// <summary>
    /// Admin (Level 1) cannot modify a role that is at Level 1 (same privilege tier).
    /// The handler's level check is <c>role.Level &lt;= caller.RoleLevel</c>; when they
    /// are equal the condition is true and the update is blocked with
    /// <c>Roles.RoleLevelNotAllowed</c>.
    /// </summary>
    [Fact]
    public async Task Admin_cannot_update_role_at_or_above_own_level()
    {
        var workspace    = new Workspace { Id = Guid.NewGuid(), Name = $"T-{Uid()}" };
        var admin     = MakeUser(AdminRoleId, workspace.Id);
        // Role at level 1 — same as Admin — cannot be modified
        var sameLevel = new Role { Id = Guid.NewGuid(), Name = $"Peer-{Uid()}", Level = 1, WorkspaceId = workspace.Id };

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.Add(admin);
        db.Roles.Add(sameLevel);
        await db.SaveChangesAsync();

        await EnableRoleManagementForAsync(admin.Id);

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(
            new UpdateRoleCommand(sameLevel.Id, "Renamed", null, 3, workspace.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal("Roles.RoleLevelNotAllowed", result.Error.Code);
    }

    /// <summary>
    /// An Admin from WorkspaceA cannot update a role that belongs to WorkspaceB.
    /// Workspaces are flat — the handler compares the role's <c>WorkspaceId</c> to the
    /// caller's session workspace and returns <c>Roles.OutOfScope</c>. This is the same
    /// scope enforcement that applies to CreateRole and AssignRolePermissions.
    /// </summary>
    [Fact]
    public async Task Admin_cannot_update_role_in_sibling_workspace()
    {
        var workspaceA = new Workspace { Id = Guid.NewGuid(), Name = $"A-{Uid()}" };
        var workspaceB = new Workspace { Id = Guid.NewGuid(), Name = $"B-{Uid()}" };
        var admin   = MakeUser(AdminRoleId, workspaceA.Id);
        var roleInB = new Role { Id = Guid.NewGuid(), Name = $"R-{Uid()}", Level = 3, WorkspaceId = workspaceB.Id };

        await using var db = SeedDb();
        db.Workspaces.AddRange(workspaceA, workspaceB);
        db.Users.Add(admin);
        db.Roles.Add(roleInB);
        await db.SaveChangesAsync();

        await EnableRoleManagementForAsync(admin.Id);

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(
            new UpdateRoleCommand(roleInB.Id, "Renamed", null, 3, workspaceB.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal("Roles.OutOfScope", result.Error.Code);
    }

    /// <summary>
    /// Role workspace ownership is fixed at creation: even a platform admin can't attach the
    /// global User role to a workspace — that would hijack its meaning for memberships there.
    /// The update fails with <c>Roles.WorkspaceImmutable</c> (validation/422) and the role stays
    /// global.
    /// </summary>
    [Fact]
    public async Task PlatformAdmin_cannot_change_role_workspace()
    {
        var sa     = MakeUser(SuperAdminRoleId, null);
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"T-{Uid()}" };

        await using var db = SeedDb();
        db.Users.Add(sa);
        db.Workspaces.Add(workspace);
        await db.SaveChangesAsync();

        await using var ctx = As(sa.Id, sa.Email);
        var result = await ctx.Sender.Send(
            new UpdateRoleCommand(UserRoleId, $"Renamed-{Uid()}", "desc", 2, workspace.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal("Roles.WorkspaceImmutable", result.Error.Code);
        Assert.Equal(ErrorType.Validation, result.Error.Type);

        await using var verifyDb = SeedDb();
        Assert.Null((await verifyDb.Roles.FindAsync(UserRoleId))!.WorkspaceId);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    /// <summary>The subset held by the limited custom role used in delegation cases.</summary>
    private static readonly string[] LimitedPermissions = ["roles.manage", "users.read"];

    /// <summary>
    /// Seeds a workspace and a caller whose membership there carries a custom Level-2
    /// role holding only <see cref="LimitedPermissions"/>.
    /// </summary>
    private async Task<(Workspace, User)> SeedMemberWithLimitedRoleAsync()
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

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.Add(caller);
        db.Roles.Add(limitedRole);
        db.RolePermissions.AddRange(db.Permissions
            .Where(p => LimitedPermissions.Contains(p.Name))
            .Select(p => new RolePermission { RoleId = limitedRole.Id, PermissionId = p.Id }));
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = callerId, WorkspaceId = workspace.Id,
            RoleId = limitedRole.Id, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();

        return (workspace, caller);
    }

    private static User MakeUser(Guid roleId, Guid? workspaceId)
    {
        var id = Guid.NewGuid();
        return new User
        {
            Id           = id,
            Email        = $"u-{Guid.NewGuid():N}@test.local",
            FirstName    = "Test",
            PasswordHash = "x",
            IsPlatformAdmin = roleId == SuperAdminRoleId,
            LastWorkspaceId = workspaceId,
            IsActive     = true,
            Mfa          = new MfaSettings { UserId = id },
            Notifications = new NotificationSettings { UserId = id }
        };
    }
}
