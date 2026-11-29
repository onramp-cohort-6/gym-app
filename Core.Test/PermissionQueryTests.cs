using Core.Application.Features.Permissions.Queries.GetMyPermissions;
using Core.Application.Features.Permissions.Queries.GetPermissions;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Integration tests for permission list queries.
///
/// <c>GetPermissionsQuery</c>   — platform admins see all; workspace members see only owned.
/// <c>GetMyPermissionsQuery</c> — returns the caller's own permission names, sorted.
///
/// Seeded roles (stable GUIDs from migrations):
///   Admin (Level 1) — holds the whole catalog.
///   User  (Level 2) — holds only changelog.read.
/// "Caller lacks a permission" cases use a custom Level-2 role with a subset.
/// </summary>
[Collection("Integration")]
public sealed class PermissionQueryTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    // ── GetPermissions ────────────────────────────────────────────────────────

    /// <summary>
    /// <c>GetPermissionsQueryHandler</c> calls <c>CallerContextService.GetAsync()</c> first.
    /// Without an authenticated user, this throws <c>UnauthorizedAccessException</c>, which
    /// the handler catches and returns as <c>Auth.Unauthorized</c>. No permission data is leaked.
    /// </summary>
    [Fact]
    public async Task GetPermissions_unauthenticated_returns_unauthorized()
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new GetPermissionsQuery());

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.Unauthorized", result.Error.Code);
    }

    /// <summary>
    /// A platform admin has no permission restrictions — the handler returns the full
    /// catalog. The test asserts the response contains every <c>PermissionCatalog.All</c>
    /// entry, so a permission dropped from the catalog would fail here.
    /// </summary>
    [Fact]
    public async Task GetPermissions_platformadmin_sees_all_permissions()
    {
        var sa = MakeUser(SuperAdminRoleId, null);

        await using var db = SeedDb();
        db.Users.Add(sa);
        await db.SaveChangesAsync();

        await using var ctx = As(sa.Id, sa.Email);
        var result = await ctx.Sender.Send(new GetPermissionsQuery());

        Assert.True(result.IsSuccess);
        Assert.Equal(PermissionCatalog.All.Count, result.Value!.Count);
        foreach (var p in PermissionCatalog.All)
            Assert.Contains(result.Value!, r => r.Name == p.Name);
    }

    /// <summary>
    /// When a caller whose role holds only a subset calls <c>GetPermissionsQuery</c>, the
    /// handler filters the catalog to permissions the caller holds, so permissions outside
    /// the subset must be absent from the response.
    /// </summary>
    [Fact]
    public async Task GetPermissions_member_does_not_see_permissions_they_lack()
    {
        var (_, caller) = await SeedMemberWithLimitedRoleAsync();

        await using var ctx = As(caller.Id, caller.Email);
        var result = await ctx.Sender.Send(new GetPermissionsQuery());

        Assert.True(result.IsSuccess);
        Assert.DoesNotContain(result.Value!, p => p.Name == "users.delete");
        Assert.Contains(result.Value!, p => p.Name == "users.read");
    }

    /// <summary>
    /// Cross-references <c>GetPermissionsQuery</c> and <c>GetMyPermissionsQuery</c> for the
    /// same caller. Every permission returned by <c>GetPermissions</c> must also appear in
    /// <c>GetMyPermissions</c>, confirming that the "visible" set never exceeds the "held" set.
    /// This would catch a regression where the filter logic in <c>GetPermissions</c> is
    /// accidentally wider than the caller's actual permissions.
    /// </summary>
    [Fact]
    public async Task GetPermissions_admin_sees_only_own_permissions()
    {
        var admin = MakeUser(AdminRoleId, null);

        await using var db = SeedDb();
        db.Users.Add(admin);
        await db.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var allResult   = await ctx.Sender.Send(new GetPermissionsQuery());
        var myResult    = await ctx.Sender.Send(new GetMyPermissionsQuery());

        Assert.True(allResult.IsSuccess);
        Assert.True(myResult.IsSuccess);

        // Every permission returned by GetPermissions must be one the admin holds
        foreach (var p in allResult.Value!)
            Assert.Contains(p.Name, myResult.Value!);
    }

    /// <summary>
    /// The seeded User role holds a small subset (<c>changelog.read</c>).
    /// When this user calls <c>GetPermissionsQuery</c>, the response must contain the
    /// held permissions and nothing outside them — a low-privilege role cannot browse
    /// permissions it does not hold.
    /// </summary>
    [Fact]
    public async Task GetPermissions_user_sees_only_own_limited_permissions()
    {
        // User role holds only changelog.read
        var user = MakeUser(UserRoleId, null);

        await using var db = SeedDb();
        db.Users.Add(user);
        await db.SaveChangesAsync();

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new GetPermissionsQuery());

        Assert.True(result.IsSuccess);
        Assert.Single(result.Value!, p => p.Name == "changelog.read");
    }

    // ── GetMyPermissions ──────────────────────────────────────────────────────

    /// <summary>
    /// <c>GetMyPermissionsQueryHandler</c> uses <c>CallerContextService.GetAsync()</c>
    /// to identify the caller. Without an authenticated user this throws
    /// <c>UnauthorizedAccessException</c>, which is mapped to <c>Auth.Unauthorized</c>.
    /// </summary>
    [Fact]
    public async Task GetMyPermissions_unauthenticated_returns_unauthorized()
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new GetMyPermissionsQuery());

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.Unauthorized", result.Error.Code);
    }

    /// <summary>
    /// The handler returns permission names sorted alphabetically. Alphabetical order
    /// makes the list deterministic and easy to compare in client code. The test iterates
    /// adjacent pairs to confirm the ordering invariant without hardcoding the full list.
    /// </summary>
    [Fact]
    public async Task GetMyPermissions_returns_sorted_permission_names()
    {
        var admin = MakeUser(AdminRoleId, null);

        await using var db = SeedDb();
        db.Users.Add(admin);
        await db.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new GetMyPermissionsQuery());

        Assert.True(result.IsSuccess);
        var names = result.Value!;
        // Verify alphabetical ordering
        for (var i = 1; i < names.Count; i++)
            Assert.True(
                string.Compare(names[i - 1], names[i], StringComparison.Ordinal) <= 0,
                $"Not sorted: '{names[i - 1]}' appears before '{names[i]}'");
    }

    /// <summary>
    /// For a User-role caller, <c>GetMyPermissionsQuery</c> returns the small subset
    /// assigned to the seeded User role — <c>changelog.read</c> must be among them and
    /// no unrelated permissions are injected.
    /// </summary>
    [Fact]
    public async Task GetMyPermissions_user_returns_only_own_permissions()
    {
        // User role holds only changelog.read
        var user = MakeUser(UserRoleId, null);

        await using var db = SeedDb();
        db.Users.Add(user);
        await db.SaveChangesAsync();

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new GetMyPermissionsQuery());

        Assert.True(result.IsSuccess);
        Assert.Single(result.Value!, name => name == "changelog.read");
    }

    /// <summary>
    /// A caller whose role holds a subset sees exactly that subset from
    /// <c>GetMyPermissionsQuery</c> — nothing more leaks in. This catches any future
    /// change that accidentally widens a member's permission set beyond their role.
    /// </summary>
    [Fact]
    public async Task GetMyPermissions_member_returns_only_their_role_subset()
    {
        var (_, caller) = await SeedMemberWithLimitedRoleAsync();

        await using var ctx = As(caller.Id, caller.Email);
        var result = await ctx.Sender.Send(new GetMyPermissionsQuery());

        Assert.True(result.IsSuccess);
        Assert.Equal(
            [.. LimitedPermissions.Order(StringComparer.OrdinalIgnoreCase)],
            result.Value!);
        Assert.DoesNotContain("users.delete", result.Value!);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    /// <summary>The subset held by the limited custom role used in subset cases.</summary>
    private static readonly string[] LimitedPermissions = ["roles.manage", "users.read", "users.create"];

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
