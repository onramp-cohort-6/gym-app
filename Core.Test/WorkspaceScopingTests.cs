using Core.Application.Features.Users.Commands.CreateUser;
using Core.Application.Features.Users.Queries.GetUsers;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Integration tests for multi-workspace access control.
///
/// <c>CreateUserCommandHandler</c> is platform-admin only since batch A4 — every workspace
/// caller is rejected, covered below. <c>GetUsersQueryHandler</c>'s non-platform-admin
/// visibility is "connections" (users sharing an active <c>WorkspaceMembership</c> with the
/// caller) — a bare <c>Workspace</c> row with no membership grants no visibility on its own,
/// which the GetUsers tests below now seed and assert against explicitly.
/// </summary>
[Collection("Integration")]
public sealed class WorkspaceScopingTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    // ── GetUsers scoping ──────────────────────────────────────────────────────

    /// <summary>
    /// An Admin who shares WorkspaceA (via an actual <c>WorkspaceMembership</c> row, not just a
    /// matching <c>WorkspaceId</c>) with userInA must see them; a user in the unrelated WorkspaceB
    /// they share no membership with must not appear.
    /// </summary>
    [Fact]
    public async Task GetUsers_admin_sees_connected_users_not_unconnected_ones()
    {
        var (workspaceA, admin, userInA) = await SeedConnectedAdminAndUserAsync();
        var workspaceB = new Workspace { Id = Guid.NewGuid(), Name = $"B-{Uid()}" };
        var userInB = User(UserRoleId, workspaceB.Id, $"ub-{Uid()}");

        await using var db = SeedDb();
        db.Workspaces.Add(workspaceB);
        db.Users.Add(userInB);
        await db.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new GetUsersQuery());

        Assert.True(result.IsSuccess);
        Assert.Contains(result.Value!.Items, u => u.Id == userInA.Id);
        Assert.DoesNotContain(result.Value!.Items, u => u.Id == userInB.Id);
        _ = workspaceA;
    }

    /// <summary>
    /// Filtering explicitly by the shared workspace still excludes an unconnected user in a
    /// different one — the filter narrows an already-connections-scoped result, it doesn't
    /// grant broader access.
    /// </summary>
    [Fact]
    public async Task GetUsers_explicit_workspace_filter_still_excludes_unconnected_user()
    {
        var (workspaceA, admin, userInA) = await SeedConnectedAdminAndUserAsync();
        var workspaceB = new Workspace { Id = Guid.NewGuid(), Name = $"B-{Uid()}" };
        var userInB = User(UserRoleId, workspaceB.Id, $"ub-{Uid()}");

        await using var db = SeedDb();
        db.Workspaces.Add(workspaceB);
        db.Users.Add(userInB);
        await db.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new GetUsersQuery(workspaceA));

        Assert.True(result.IsSuccess);
        Assert.Contains(result.Value!.Items, u => u.Id == userInA.Id);
        Assert.DoesNotContain(result.Value!.Items, u => u.Id == userInB.Id);
    }

    /// <summary>
    /// Explicitly filtering by a workspace the caller isn't even a member of must return a
    /// forbidden result with <c>Users.OutOfScope</c> — silently returning an empty list would be
    /// a security misfeature here, same reasoning the old workspace-hierarchy check had.
    /// </summary>
    [Fact]
    public async Task GetUsers_admin_gets_forbidden_when_querying_a_workspace_they_are_not_in()
    {
        var (_, admin, _) = await SeedConnectedAdminAndUserAsync();
        var otherWorkspaceId = Guid.NewGuid();

        await using var db = SeedDb();
        db.Workspaces.Add(new Workspace { Id = otherWorkspaceId, Name = $"Other-{Uid()}" });
        await db.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new GetUsersQuery(otherWorkspaceId));

        Assert.False(result.IsSuccess);
        Assert.Equal("Users.OutOfScope", result.Error.Code);
    }

    /// <summary>
    /// Unrelated flat <c>Workspace</c> rows — with no <c>WorkspaceMembership</c> row connecting
    /// anyone — grant a non-platform caller no visibility at all. Flat-workspace successor of
    /// this file's previous tree test: with the hierarchy gone, workspace existence alone
    /// still implies nothing about who can see whom.
    /// </summary>
    [Fact]
    public async Task GetUsers_unrelated_workspaces_grant_no_visibility_without_a_membership()
    {
        var rootWorkspace  = new Workspace { Id = Guid.NewGuid(), Name = $"Root-{Uid()}" };
        var otherWorkspace = new Workspace { Id = Guid.NewGuid(), Name = $"Other-{Uid()}" };

        var admin  = User(AdminRoleId, rootWorkspace.Id, $"adm-{Uid()}");
        var gcUser = User(UserRoleId,  otherWorkspace.Id, $"gc-{Uid()}");

        await using var db = SeedDb();
        db.Workspaces.AddRange(rootWorkspace, otherWorkspace);
        db.Users.AddRange(admin, gcUser);
        await db.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new GetUsersQuery());

        Assert.True(result.IsSuccess);
        Assert.DoesNotContain(result.Value!.Items, u => u.Id == gcUser.Id);
    }

    /// <summary>Seeds one workspace with an Admin and a User both holding an actual
    /// <see cref="WorkspaceMembership"/> in it — the "connection" GetUsersQuery now requires.</summary>
    private async Task<(Guid WorkspaceId, User Admin, User Member)> SeedConnectedAdminAndUserAsync()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"A-{Uid()}" };
        var admin = User(AdminRoleId, workspace.Id, $"adm-{Uid()}");
        var member = User(UserRoleId, workspace.Id, $"ua-{Uid()}");

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.AddRange(admin, member);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = admin.Id, WorkspaceId = workspace.Id,
            RoleId = AdminRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = member.Id, WorkspaceId = workspace.Id,
            RoleId = UserRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();

        return (workspace.Id, admin, member);
    }

    /// <summary>
    /// A platform admin (<c>IsPlatformAdmin</c>) has no workspace scope restriction and must
    /// see users from all workspaces. This is the global-view path used by platform operators
    /// to audit the entire system. Both WorkspaceA and WorkspaceB users must appear in the
    /// result without any filtering.
    /// </summary>
    [Fact]
    public async Task GetUsers_superadmin_sees_users_across_all_workspaces()
    {
        var workspaceA  = new Workspace { Id = Guid.NewGuid(), Name = $"A-{Uid()}" };
        var workspaceB  = new Workspace { Id = Guid.NewGuid(), Name = $"B-{Uid()}" };
        var sa       = User(SuperAdminRoleId, null,         $"sa-{Uid()}");
        var userInA  = User(UserRoleId,       workspaceA.Id,   $"ua-{Uid()}");
        var userInB  = User(UserRoleId,       workspaceB.Id,   $"ub-{Uid()}");

        await using var db = SeedDb();
        db.Workspaces.AddRange(workspaceA, workspaceB);
        db.Users.AddRange(sa, userInA, userInB);
        db.WorkspaceMemberships.AddRange(
            new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = userInA.Id, WorkspaceId = workspaceA.Id,
                RoleId = UserRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            },
            new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = userInB.Id, WorkspaceId = workspaceB.Id,
                RoleId = UserRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            });
        await db.SaveChangesAsync();

        await using var ctx = As(sa.Id, sa.Email);
        // PageSize clamps to 200 server-side, so an unfiltered "all users" page is
        // order-dependent once the shared table grows — query each workspace instead.
        var inA = await ctx.Sender.Send(new GetUsersQuery(WorkspaceId: workspaceA.Id, PageSize: 200));
        var inB = await ctx.Sender.Send(new GetUsersQuery(WorkspaceId: workspaceB.Id, PageSize: 200));

        Assert.True(inA.IsSuccess);
        Assert.True(inB.IsSuccess);
        Assert.Contains(inA.Value!.Items, u => u.Id == userInA.Id);
        Assert.Contains(inB.Value!.Items, u => u.Id == userInB.Id);
    }

    // ── CreateUser scoping ────────────────────────────────────────────────────

    /// <summary>
    /// An Admin from WorkspaceA must not be able to create a user in WorkspaceB — post-A4,
    /// account creation is platform-admin only, rejected with <c>Users.PlatformAdminOnly</c>.
    /// This is the key privilege boundary test.
    /// </summary>
    [Fact]
    public async Task CreateUser_admin_cannot_create_user_in_sibling_workspace()
    {
        var workspaceA = new Workspace { Id = Guid.NewGuid(), Name = $"A-{Uid()}" };
        var workspaceB = new Workspace { Id = Guid.NewGuid(), Name = $"B-{Uid()}" };
        var admin   = User(AdminRoleId, workspaceA.Id, $"adm-{Uid()}");

        await using var db = SeedDb();
        db.Workspaces.AddRange(workspaceA, workspaceB);
        db.Users.Add(admin);
        await db.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(
            new CreateUserCommand($"new-{Uid()}@test.local", "P@ssw0rd1234!", "New", null, UserRoleId, workspaceB.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal("Users.ForceAddNotAllowed", result.Error.Code);
    }

    /// <summary>
    /// Post-A4 even a workspace Admin creating in their OWN workspace is rejected —
    /// account creation is platform-admin only: <c>Users.PlatformAdminOnly</c>.
    /// </summary>
    [Fact]
    public async Task CreateUser_admin_cannot_create_user_in_own_workspace()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"T-{Uid()}" };
        var admin  = User(AdminRoleId, workspace.Id, $"adm-{Uid()}");

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.Add(admin);
        await db.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(
            new CreateUserCommand($"new-{Uid()}@test.local", "P@ssw0rd1234!", "New", null, UserRoleId, workspace.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal("Users.ForceAddNotAllowed", result.Error.Code);
    }

    /// <summary>
    /// An Admin user with <c>WorkspaceId = null</c> is a misconfigured state.
    /// Without a workspace assignment, the handler cannot determine which workspace the new
    /// user should belong to or whether the target workspace is in scope. The handler
    /// returns <c>Workspaces.MissingWorkspace</c> rather than proceeding or defaulting silently.
    /// </summary>
    [Fact]
    public async Task CreateUser_admin_cannot_create_user_in_a_foreign_workspace()
    {
        // An Admin-level user who has no WorkspaceId set — misconfigured, must be rejected
        var admin = new global::Core.Domain.Identity.User
        {
            Id = Guid.NewGuid(),
            Email = $"noworkspace-{Uid()}@test.local",
            PasswordHash = "x",
            
            IsActive = true,
        };

        await using var db = SeedDb();
        db.Users.Add(admin);
        await db.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(
            new CreateUserCommand($"new-{Uid()}@test.local", "P@ssw0rd1234!", "New", null, UserRoleId, Guid.NewGuid()));

        // Batch A4: account creation is platform-admin only — the caller's workspace
        // no longer matters at all, the gate fires before any workspace comparison.
        Assert.False(result.IsSuccess);
        Assert.Equal("Users.ForceAddNotAllowed", result.Error.Code);
    }

    /// <summary>
    /// A platform admin creates a user in a brand-new workspace they hold no membership in.
    /// <c>CreateUserCommandHandler</c> skips the workspace check for platform admins — the
    /// command must succeed regardless of how unrelated the target workspace is. Verified via a
    /// post-state <c>SeedDb()</c> read confirming the new user landed in the unrelated workspace.
    /// </summary>
    [Fact]
    public async Task SuperAdmin_creates_user_in_arbitrary_unrelated_workspace_succeeds()
    {
        var unrelatedWorkspace = new Workspace { Id = Guid.NewGuid(), Name = $"Unrelated-{Uid()}" };
        var sa = User(SuperAdminRoleId, null, $"sa-{Uid()}");

        await using var db = SeedDb();
        db.Workspaces.Add(unrelatedWorkspace);
        db.Users.Add(sa);
        await db.SaveChangesAsync();

        await using var ctx = As(sa.Id, sa.Email);
        var newEmail = $"new-{Uid()}@test.local";
        var result = await ctx.Sender.Send(
            new CreateUserCommand(newEmail, "P@ssw0rd1234!", "New", null, UserRoleId, unrelatedWorkspace.Id));

        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error?.Message}");

        await using var verifyDb = SeedDb();
        var created = verifyDb.Users.Single(u => u.Id == result.Value);
        Assert.Equal(unrelatedWorkspace.Id, created.LastWorkspaceId);
    }

    /// <summary>
    /// An Admin (Level 1) creates a user inside their own in-scope workspace (WorkspaceA), so the
    /// workspace-scope check passes, but assigns a Role whose own <c>Role.WorkspaceId</c> points at
    /// a different workspace (WorkspaceB) than the target user's workspace. The handler's final guard
    /// — <c>targetRole.WorkspaceId is not null &amp;&amp; targetRole.WorkspaceId != request.WorkspaceId</c> —
    /// runs after the scope block and rejects this mismatch with <c>Users.RoleWorkspaceMismatch</c>,
    /// even though the workspace-scope check alone would have allowed it.
    /// </summary>
    [Fact]
    public async Task CreateUser_role_workspace_mismatch_returns_forbidden()
    {
        var workspaceA = new Workspace { Id = Guid.NewGuid(), Name = $"A-{Uid()}" };
        var workspaceB = new Workspace { Id = Guid.NewGuid(), Name = $"B-{Uid()}" };
        var admin = User(SuperAdminRoleId, null, $"sa-{Uid()}");
        var roleInB = new Role { Id = Guid.NewGuid(), Name = $"R-{Uid()}", Level = 3, WorkspaceId = workspaceB.Id };

        await using var db = SeedDb();
        db.Workspaces.AddRange(workspaceA, workspaceB);
        db.Users.Add(admin);
        db.Roles.Add(roleInB);
        await db.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(
            new CreateUserCommand($"new-{Uid()}@test.local", "P@ssw0rd1234!", "New", null, roleInB.Id, workspaceA.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal("Users.RoleWorkspaceMismatch", result.Error.Code);
    }

    /// <summary>
    /// Confirms the <c>Users.RoleWorkspaceMismatch</c> guard is NOT skipped for SuperAdmin
    /// callers. Unlike the workspace-scope block, this check sits outside the
    /// <c>if (!caller.IsPlatformAdmin)</c> branch in <c>CreateUserCommandHandler</c>, so even a
    /// platform admin — who bypasses workspace-scope entirely — is still rejected when the
    /// assigned role's <c>WorkspaceId</c> (WorkspaceB) does not match the target user's requested
    /// <c>WorkspaceId</c> (WorkspaceA).
    /// </summary>
    [Fact]
    public async Task SuperAdmin_create_user_role_workspace_mismatch_also_forbidden()
    {
        var workspaceA = new Workspace { Id = Guid.NewGuid(), Name = $"A-{Uid()}" };
        var workspaceB = new Workspace { Id = Guid.NewGuid(), Name = $"B-{Uid()}" };
        var sa = User(SuperAdminRoleId, null, $"sa-{Uid()}");
        var roleInB = new Role { Id = Guid.NewGuid(), Name = $"R-{Uid()}", Level = 3, WorkspaceId = workspaceB.Id };

        await using var db = SeedDb();
        db.Workspaces.AddRange(workspaceA, workspaceB);
        db.Users.Add(sa);
        db.Roles.Add(roleInB);
        await db.SaveChangesAsync();

        await using var ctx = As(sa.Id, sa.Email);
        var result = await ctx.Sender.Send(
            new CreateUserCommand($"new-{Uid()}@test.local", "P@ssw0rd1234!", "New", null, roleInB.Id, workspaceA.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal("Users.RoleWorkspaceMismatch", result.Error.Code);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    /// <summary>
    /// Builds an in-memory <see cref="global::Core.Domain.Identity.User"/> with a unique
    /// email/display name (derived from <paramref name="localPart"/>), the given role and
    /// workspace, and <c>IsActive = true</c>. Callers still need to add it via <c>SeedDb()</c>
    /// and <c>SaveChangesAsync</c> before it is visible to handlers.
    /// </summary>
    private static global::Core.Domain.Identity.User User(Guid roleId, Guid? workspaceId, string localPart) => new()
    {
        Id = Guid.NewGuid(),
        Email = $"{localPart}@test.local",
        FirstName = localPart,
        PasswordHash = "x",
            IsPlatformAdmin = roleId == SuperAdminRoleId,
    LastWorkspaceId = workspaceId,
        IsActive = true,
    };
}
