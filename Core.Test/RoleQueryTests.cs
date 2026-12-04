using Core.Application.Features.Roles.Queries.GetRoles;
using Core.Domain.Identity;
using Core.Application.Common.Paging;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Integration tests for role list queries.
///
/// <c>GetRolesQuery</c> — returns global template roles plus custom roles of the caller's
///                       session workspace (platform admin: all workspaces).
/// </summary>
[Collection("Integration")]
public sealed class RoleQueryTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    // ── GetRoles ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Without authentication, <c>CallerContextService.GetAsync()</c> throws
    /// <c>UnauthorizedAccessException</c> and the handler returns <c>Auth.Unauthorized</c>.
    /// No role data is returned to anonymous callers.
    /// </summary>
    [Fact]
    public async Task GetRoles_unauthenticated_returns_unauthorized()
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new GetRolesQuery());

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.Unauthorized", result.Error.Code);
    }

    /// <summary>
    /// An Admin user with <c>WorkspaceId = null</c> is a misconfigured state.
    /// The handler cannot scope the roles query to a workspace without knowing
    /// the caller's workspace, so it returns <c>Workspaces.MissingWorkspace</c> rather than
    /// returning an unscoped global list. Since batch A2 every authenticated caller has a
    /// session workspace (auto-provisioned Personal here — the <c>Workspaces.MissingWorkspace</c>
    /// state can no longer occur), so the assertion is that only global + own-workspace roles
    /// come back — never another workspace's.
    /// </summary>
    [Fact]
    public async Task GetRoles_admin_returns_only_global_and_own_workspace_roles()
    {
        var foreignWorkspace = new Workspace { Id = Guid.NewGuid(), Name = $"F-{Uid()}" };
        var foreignRole = new Role { Id = Guid.NewGuid(), Name = $"Foreign-{Uid()}", Level = 3, WorkspaceId = foreignWorkspace.Id };
        var admin = MakeUser(AdminRoleId, null);

        await using var db = SeedDb();
        db.Workspaces.Add(foreignWorkspace);
        db.Roles.Add(foreignRole);
        db.Users.Add(admin);
        await db.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new GetRolesQuery());

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.DoesNotContain(await ctx.Sender.AllAsync(p => new GetRolesQuery(p, PageRequest.MaxPageSize)), r => r.Id == foreignRole.Id);
    }

    /// <summary>
    /// An Admin queries roles within their own workspace. The custom role seeded in that
    /// workspace must appear in the result. This is the normal, happy-path read for role management.
    /// </summary>
    [Fact]
    public async Task GetRoles_admin_sees_roles_in_own_workspace()
    {
        var workspace    = new Workspace { Id = Guid.NewGuid(), Name = $"T-{Uid()}" };
        var admin     = MakeUser(AdminRoleId, workspace.Id);
        var ownRole   = new Role { Id = Guid.NewGuid(), Name = $"Own-{Uid()}", Level = 3, WorkspaceId = workspace.Id };

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.Add(admin);
        db.Roles.Add(ownRole);
        await db.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new GetRolesQuery());

        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error.Message}");
        Assert.Contains(await ctx.Sender.AllAsync(p => new GetRolesQuery(p, PageRequest.MaxPageSize)), r => r.Id == ownRole.Id);
    }

    /// <summary>
    /// Roles belonging to a sibling workspace (WorkspaceB, while the admin is in WorkspaceA) must
    /// not appear in the admin's role list. The handler filters roles to the caller's
    /// session workspace — workspaces are flat, so roles in any other workspace are
    /// excluded.
    /// </summary>
    [Fact]
    public async Task GetRoles_admin_does_not_see_roles_in_sibling_workspace()
    {
        var workspaceA      = new Workspace { Id = Guid.NewGuid(), Name = $"A-{Uid()}" };
        var workspaceB      = new Workspace { Id = Guid.NewGuid(), Name = $"B-{Uid()}" };
        var admin        = MakeUser(AdminRoleId, workspaceA.Id);
        var roleInB      = new Role { Id = Guid.NewGuid(), Name = $"B-{Uid()}", Level = 3, WorkspaceId = workspaceB.Id };

        await using var db = SeedDb();
        db.Workspaces.AddRange(workspaceA, workspaceB);
        db.Users.Add(admin);
        db.Roles.Add(roleInB);
        await db.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new GetRolesQuery());

        Assert.True(result.IsSuccess);
        Assert.DoesNotContain(await ctx.Sender.AllAsync(p => new GetRolesQuery(p, PageRequest.MaxPageSize)), r => r.Id == roleInB.Id);
    }

    /// <summary>
    /// A platform admin (<c>IsPlatformAdmin</c>) has no workspace scoping constraint and can
    /// see all roles across the entire system. Both WorkspaceA-scoped and WorkspaceB-scoped
    /// roles must appear in the platform admin's role list.
    /// </summary>
    [Fact]
    public async Task GetRoles_superadmin_sees_roles_across_all_workspaces()
    {
        var workspaceA  = new Workspace { Id = Guid.NewGuid(), Name = $"A-{Uid()}" };
        var workspaceB  = new Workspace { Id = Guid.NewGuid(), Name = $"B-{Uid()}" };
        var sa       = MakeUser(SuperAdminRoleId, null);
        var roleInA  = new Role { Id = Guid.NewGuid(), Name = $"A-{Uid()}", Level = 3, WorkspaceId = workspaceA.Id };
        var roleInB  = new Role { Id = Guid.NewGuid(), Name = $"B-{Uid()}", Level = 3, WorkspaceId = workspaceB.Id };

        await using var db = SeedDb();
        db.Workspaces.AddRange(workspaceA, workspaceB);
        db.Users.Add(sa);
        db.Roles.AddRange(roleInA, roleInB);
        await db.SaveChangesAsync();

        await using var ctx = As(sa.Id, sa.Email);
        var result = await ctx.Sender.Send(new GetRolesQuery());

        Assert.True(result.IsSuccess);
        Assert.Contains(await ctx.Sender.AllAsync(p => new GetRolesQuery(p, PageRequest.MaxPageSize)), r => r.Id == roleInA.Id);
        Assert.Contains(await ctx.Sender.AllAsync(p => new GetRolesQuery(p, PageRequest.MaxPageSize)), r => r.Id == roleInB.Id);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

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
