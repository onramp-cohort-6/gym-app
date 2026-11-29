using Microsoft.EntityFrameworkCore;
using Core.Application.Features.Users.Commands.CreateUser;
using Core.Application.Features.Users.Commands.UpdateUser;
using Core.Application.Features.Users.Queries.GetUserById;
using Core.Application.Features.Users.Queries.GetUsers;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Integration tests for user query operations: GET /users and GET /users/:id.
///
/// Covers:
///   - isActive and isDeleted always present (unconditional)
///   - roleLevel joined from Role entity
///   - workspaceId filter
///   - addresses included in response
///   - GET /users/:id 404 for unknown or soft-deleted users
///   - GET /users/:id workspace scoping
/// </summary>
[Collection("Integration")]
public sealed class UserQueryTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    // ── GET /users ────────────────────────────────────────────────────────────

    /// <summary>
    /// Seeds an Admin plus two Level-2 users in the same workspace and calls the default
    /// <c>GetUsersQuery()</c> as the Admin. Confirms <c>RoleLevel</c> is joined correctly
    /// from the <c>Role</c> entity and that <c>IsActive</c>/<c>IsDeleted</c> are always
    /// projected onto every list row regardless of caller level.
    /// </summary>
    [Fact]
    public async Task GetUsers_returns_non_deleted_users_with_role_level_and_both_status_fields()
    {
        var (workspace, admin) = await SeedAdminInWorkspaceAsync();
        var user1 = await SeedUserInWorkspaceAsync(workspace.Id);
        var user2 = await SeedUserInWorkspaceAsync(workspace.Id);

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new GetUsersQuery());

        Assert.True(result.IsSuccess);
        var users = result.Value!.Items;

        var r1 = users.FirstOrDefault(u => u.Id == user1.Id);
        var r2 = users.FirstOrDefault(u => u.Id == user2.Id);

        Assert.NotNull(r1);
        Assert.NotNull(r2);

        // roleLevel must come from Role entity (Level 2 = UserRole)
        Assert.Equal(2, r1.RoleLevel);
        Assert.Equal(2, r2.RoleLevel);

        // isActive and isDeleted must always be present regardless of caller level
        Assert.True(r1.IsActive);
        Assert.False(r1.IsDeleted);
        Assert.True(r2.IsActive);
        Assert.False(r2.IsDeleted);
    }

    /// <summary>
    /// Seeds two separate workspaces, each with one user, and a platform-admin caller who
    /// passes an explicit <c>WorkspaceId</c> filter for workspace A. Confirms the handler
    /// narrows <c>visibleWorkspaceIds</c> down to exactly the requested workspace, so
    /// workspace B's user never appears in the result.
    /// </summary>
    [Fact]
    public async Task GetUsers_with_workspace_filter_returns_only_users_in_that_workspace()
    {
        var workspaceA = await SeedWorkspaceAsync();
        var workspaceB = await SeedWorkspaceAsync();

        var superAdmin = await SeedSuperAdminAsync();
        var userInA = await SeedUserInWorkspaceAsync(workspaceA.Id);
        await SeedUserInWorkspaceAsync(workspaceB.Id);

        await using var ctx = As(superAdmin.Id, superAdmin.Email);
        var result = await ctx.Sender.Send(new GetUsersQuery(WorkspaceId: workspaceA.Id));

        Assert.True(result.IsSuccess);
        var users = result.Value!.Items;

        Assert.Contains(users, u => u.Id == userInA.Id);
        Assert.DoesNotContain(users, u => u.WorkspaceId == workspaceB.Id);
    }

    /// <summary>
    /// Seeds an Admin and a regular user, then soft-deletes the user directly in the
    /// database (bypassing the command layer). Calling <c>GetUsersQuery()</c> as the
    /// Admin (<c>includeDeleted: false</c> because Admin is not SuperAdmin) must exclude
    /// the soft-deleted row from the result set.
    /// </summary>
    [Fact]
    public async Task GetUsers_does_not_return_soft_deleted_users_to_admin()
    {
        var (workspace, admin) = await SeedAdminInWorkspaceAsync();
        var user = await SeedUserInWorkspaceAsync(workspace.Id);

        // Soft-delete the user directly in the DB
        await using var db = SeedDb();
        var u = await db.Users.FindAsync(user.Id);
        u!.IsDeleted = true;
        u.IsActive = false;
        await db.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new GetUsersQuery());

        Assert.True(result.IsSuccess);
        Assert.DoesNotContain(result.Value!.Items, u => u.Id == user.Id);
    }

    /// <summary>
    /// Seeds a user with two addresses and confirms <c>GetUsersQuery()</c> includes the
    /// full address collection (via the repository's <c>Include(u => u.Addresses)</c>)
    /// on each list row, not just a subset or count.
    /// </summary>
    [Fact]
    public async Task GetUsers_returns_addresses_for_each_user()
    {
        var (workspace, admin) = await SeedAdminInWorkspaceAsync();
        var user = await SeedUserInWorkspaceAsync(workspace.Id);

        await using var db = SeedDb();
        db.Addresses.Add(new Address
        {
            Id = Guid.NewGuid(), UserId = user.Id,
            Street = "123 Main St", City = "London", PostalCode = "SW1", Country = "GB"
        });
        db.Addresses.Add(new Address
        {
            Id = Guid.NewGuid(), UserId = user.Id,
            Label = "Home", Street = "456 Side Rd", City = "Manchester", PostalCode = "M1", Country = "GB"
        });
        await db.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new GetUsersQuery());

        Assert.True(result.IsSuccess);
        var row = result.Value!.Items.First(u => u.Id == user.Id);
        Assert.Equal(2, row.Addresses.Count);
    }

    /// <summary>
    /// Calls <c>GetUsersQuery()</c> with no authenticated user. <c>ICallerContextService</c>
    /// must fail before any workspace-scoping logic runs, so the handler short-circuits with
    /// <c>Auth.Unauthorized</c>.
    /// </summary>
    [Fact]
    public async Task GetUsers_anonymous_caller_returns_unauthorized()
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new GetUsersQuery());

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.Unauthorized", result.Error.Code);
    }

    // ── GET /users/:id ────────────────────────────────────────────────────────

    /// <summary>
    /// Seeds a user with a full set of optional profile fields (username, phone,
    /// date of birth, last-online timestamp) and one address, then
    /// fetches it via <c>GetUserByIdQuery</c> as an in-scope Admin. Confirms every
    /// profile field and the address collection round-trip correctly through the
    /// projection, not just the identity fields.
    /// </summary>
    [Fact]
    public async Task GetUserById_returns_full_user_including_addresses_and_profile_fields()
    {
        var (workspace, admin) = await SeedAdminInWorkspaceAsync();
        var user = await SeedUserInWorkspaceAsync(workspace.Id);

        var addressId = Guid.NewGuid();
        await using var db = SeedDb();
        var u = await db.Users.FindAsync(user.Id);
        u!.Username = "jdoe";
        u.DateOfBirth = "15/04/1988";
        db.Addresses.Add(new Address
        {
            Id = addressId, UserId = user.Id,
            Label = "Work", Street = "1 Corp Ave", City = "London", PostalCode = "EC1", Country = "GB"
        });
        db.PhoneNumbers.Add(new PhoneNumber
        {
            Id = Guid.NewGuid(), UserId = user.Id, Number = "+44 7700 900000"
        });
        await db.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new GetUserByIdQuery(user.Id));

        Assert.True(result.IsSuccess);
        var r = result.Value!;

        Assert.Equal(user.Id, r.Id);
        Assert.Equal("jdoe", r.Username);
        Assert.Single(r.PhoneNumbers);
        Assert.Equal("+44 7700 900000", r.PhoneNumbers[0].Number);
        Assert.Equal("15/04/1988", r.DateOfBirth);
        Assert.True(r.IsActive);
        Assert.False(r.IsDeleted);
        Assert.Equal(2, r.RoleLevel);
        Assert.Single(r.Addresses);
        Assert.Equal(addressId, r.Addresses[0].Id);
        Assert.Equal("Work", r.Addresses[0].Label);
    }

    /// <summary>
    /// Requests a random, never-seeded <c>Guid</c> via <c>GetUserByIdQuery</c> as a
    /// SuperAdmin. The repository returns <c>null</c>, so the handler's
    /// <c>row is null || row.IsDeleted</c> guard fires with <c>Users.NotFound</c>
    /// regardless of caller privilege level.
    /// </summary>
    [Fact]
    public async Task GetUserById_unknown_id_returns_not_found()
    {
        var superAdmin = await SeedSuperAdminAsync();

        await using var ctx = As(superAdmin.Id, superAdmin.Email);
        var result = await ctx.Sender.Send(new GetUserByIdQuery(Guid.NewGuid()));

        Assert.False(result.IsSuccess);
        Assert.Equal("Users.NotFound", result.Error.Code);
    }

    /// <summary>
    /// Seeds a user then soft-deletes it directly in the database. Fetching it via
    /// <c>GetUserByIdQuery</c> as the workspace Admin must hit the <c>row.IsDeleted</c>
    /// branch of the not-found guard, returning <c>Users.NotFound</c> — deleted users
    /// are indistinguishable from unknown ones to callers.
    /// </summary>
    [Fact]
    public async Task GetUserById_soft_deleted_user_returns_not_found()
    {
        var (workspace, admin) = await SeedAdminInWorkspaceAsync();
        var user = await SeedUserInWorkspaceAsync(workspace.Id);

        await using var db = SeedDb();
        var u = await db.Users.FindAsync(user.Id);
        u!.IsDeleted = true;
        await db.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new GetUserByIdQuery(user.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal("Users.NotFound", result.Error.Code);
    }

    /// <summary>
    /// Seeds an Admin in workspace A and a target user in unrelated workspace B. The handler's
    /// connections check (<c>GetConnectedUserIdsAsync</c> — users sharing an active membership
    /// with the caller) does not contain the target, hitting the
    /// <c>!connectedUserIds.Contains(request.UserId)</c> branch → <c>Users.OutOfScope</c>.
    /// </summary>
    [Fact]
    public async Task GetUserById_user_in_sibling_workspace_returns_forbidden()
    {
        var workspaceA = await SeedWorkspaceAsync();
        var workspaceB = await SeedWorkspaceAsync();

        var admin = await SeedUserWithRoleAsync(AdminRoleId, workspaceA.Id);
        var targetInB = await SeedUserWithRoleAsync(UserRoleId, workspaceB.Id);

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new GetUserByIdQuery(targetInB.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal("Users.OutOfScope", result.Error.Code);
    }

    /// <summary>
    /// Calls <c>GetUserByIdQuery</c> with no authenticated user. <c>ICallerContextService</c>
    /// fails before the repository is even queried, so the handler returns
    /// <c>Auth.Unauthorized</c> regardless of whether the target user exists.
    /// </summary>
    [Fact]
    public async Task GetUserById_anonymous_caller_returns_unauthorized()
    {
        var user = await SeedUserWithRoleAsync(UserRoleId, Guid.Parse("00000000-0000-0000-0000-000000000010"));

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new GetUserByIdQuery(user.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.Unauthorized", result.Error.Code);
    }

    /// <summary>
    /// A platform admin (<c>IsPlatformAdmin</c>) calls <c>GetUsersQuery</c> and must receive
    /// soft-deleted users in the result. The handler passes <c>includeDeleted: true</c> on the
    /// platform-admin path, meaning platform callers get the full picture including deactivated
    /// accounts — useful for audit and support workflows.
    /// </summary>
    [Fact]
    public async Task GetUsers_superadmin_sees_deleted_users()
    {
        var workspace = await SeedWorkspaceAsync();
        var superAdmin = await SeedSuperAdminAsync();
        var user = await SeedUserInWorkspaceAsync(workspace.Id);

        await using var db = SeedDb();
        var u = await db.Users.FindAsync(user.Id);
        u!.IsDeleted = true;
        u.IsActive = false;
        await db.SaveChangesAsync();

        await using var ctx = As(superAdmin.Id, superAdmin.Email);
        // WorkspaceId filter isolates the result set — PageSize clamps to 200 server-side, so an
        // unfiltered "all users" read becomes order-dependent once the shared table grows.
        var result = await ctx.Sender.Send(new GetUsersQuery(WorkspaceId: workspace.Id, PageSize: 200));

        Assert.True(result.IsSuccess);
        Assert.Contains(result.Value!.Items, r => r.Id == user.Id);
    }

    /// <summary>
    /// With exactly 3 users visible to the caller and <c>PageSize = 1</c>, requesting
    /// <c>Page = 2</c> must return exactly 1 item; <c>TotalCount</c> must be 3 and
    /// <c>TotalPages</c> must be 3. A <c>WorkspaceId</c> filter isolates the result set so
    /// users from other tests do not pollute the count.
    /// </summary>
    [Fact]
    public async Task GetUsers_pagination_second_page_returns_correct_slice()
    {
        var workspace = await SeedWorkspaceAsync();
        var superAdmin = await SeedSuperAdminAsync();
        await SeedUserInWorkspaceAsync(workspace.Id);
        await SeedUserInWorkspaceAsync(workspace.Id);
        await SeedUserInWorkspaceAsync(workspace.Id);

        await using var ctx = As(superAdmin.Id, superAdmin.Email);
        var result = await ctx.Sender.Send(new GetUsersQuery(WorkspaceId: workspace.Id, Page: 2, PageSize: 1));

        Assert.True(result.IsSuccess);
        Assert.Single(result.Value!.Items);
        Assert.Equal(3, result.Value!.TotalCount);
        Assert.Equal(3, result.Value!.TotalPages);
        Assert.Equal(2, result.Value!.Page);
    }

    /// <summary>
    /// The handler filters the query result to <c>u.RoleLevel &gt; caller.RoleLevel</c>
    /// so admins never see peers or superiors. A second Admin-role user seeded in the same
    /// workspace must be silently excluded from the list — this is not an error, just invisible
    /// — while lower-level users remain visible.
    /// </summary>
    [Fact]
    public async Task GetUsers_admin_does_not_see_same_level_role_users()
    {
        var (workspace, admin) = await SeedAdminInWorkspaceAsync();
        var secondAdmin = await SeedUserWithRoleAsync(AdminRoleId, workspace.Id);
        var regularUser = await SeedUserInWorkspaceAsync(workspace.Id);

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new GetUsersQuery());

        Assert.True(result.IsSuccess);
        Assert.DoesNotContain(result.Value!.Items, u => u.Id == secondAdmin.Id);
        Assert.Contains(result.Value!.Items, u => u.Id == regularUser.Id);
    }

    /// <summary>
    /// Post-A3, <c>GetUserById</c> scopes through shared memberships — and now applies the
    /// list's level rule on top: a workspace Admin can NOT inspect a same-level admin peer
    /// (equal level is hidden, <c>Users.OutOfScope</c>), and an unconnected user is
    /// <c>Users.OutOfScope</c> as before.
    /// </summary>
    [Fact]
    public async Task GetUserById_admin_cannot_see_connected_same_level_or_unconnected_user()
    {
        var (workspace, admin) = await SeedAdminInWorkspaceAsync();
        var peerAdmin = await SeedUserWithRoleAsync(AdminRoleId, workspace.Id);
        var unrelatedWorkspace = await SeedWorkspaceAsync();
        var unrelated = await SeedUserWithRoleAsync(UserRoleId, unrelatedWorkspace.Id);

        await using var ctx = As(admin.Id, admin.Email);
        var connected = await ctx.Sender.Send(new GetUserByIdQuery(peerAdmin.Id));
        Assert.False(connected.IsSuccess);
        Assert.Equal("Users.OutOfScope", connected.Error.Code);

        var unconnected = await ctx.Sender.Send(new GetUserByIdQuery(unrelated.Id));
        Assert.False(unconnected.IsSuccess);
        Assert.Equal("Users.OutOfScope", unconnected.Error.Code);
    }

    /// <summary>
    /// Seeds an orphaned user (no active <c>WorkspaceMembership</c>) and calls
    /// <c>GetUsersQuery()</c> as a platform admin with a large <c>PageSize</c> to avoid
    /// pagination clipping. The repository's membership-existence filter
    /// (<c>WorkspaceMemberships.Any(m =&gt; m.UserId == u.Id &amp;&amp; m.IsActive)</c>) runs
    /// unconditionally — before any scoping or platform-admin branch — so the orphaned user
    /// must never appear in the list, even to the most privileged caller.
    /// </summary>
    [Fact]
    public async Task GetUsers_excludes_users_with_null_workspace_even_for_superadmin()
    {
        var superAdmin = await SeedSuperAdminAsync();
        var orphan = await SeedUserWithNullWorkspaceAsync(UserRoleId);

        await using var ctx = As(superAdmin.Id, superAdmin.Email);
        var result = await ctx.Sender.Send(new GetUsersQuery(PageSize: 10000));

        Assert.True(result.IsSuccess);
        Assert.DoesNotContain(result.Value!.Items, u => u.Id == orphan.Id);
    }

    /// <summary>
    /// Contrasts with <see cref="GetUsers_excludes_users_with_null_workspace_even_for_superadmin"/>:
    /// the same orphaned user (no active membership) IS retrievable via
    /// <c>GetUserByIdQuery</c> by a platform admin, because
    /// <see cref="Core.Application.Features.Users.Queries.GetUserById.GetUserByIdQueryHandler"/>
    /// skips its entire connections/scope block when <c>caller.IsPlatformAdmin</c> is true.
    /// The user is invisible in the list query but fetchable
    /// directly by ID — this is expected, existing behavior, not a bug.
    /// </summary>
    [Fact]
    public async Task GetUserById_superadmin_can_fetch_user_with_null_workspace()
    {
        var superAdmin = await SeedSuperAdminAsync();
        var orphan = await SeedUserWithNullWorkspaceAsync(UserRoleId);

        await using var ctx = As(superAdmin.Id, superAdmin.Email);
        var result = await ctx.Sender.Send(new GetUserByIdQuery(orphan.Id));

        Assert.True(result.IsSuccess);
        Assert.Equal(orphan.Id, result.Value!.Id);
        Assert.Null(result.Value!.WorkspaceId);
    }

    /// <summary>
    /// A non-platform Admin (Level 1) requests a target user who holds no active membership.
    /// In <c>GetUserByIdQueryHandler</c> the connections guard
    /// (<c>!connectedUserIds.Contains(request.UserId)</c>) rejects the request before any
    /// role-level check runs, so this exercises a distinct seeding state from the
    /// sibling-workspace case (<see cref="GetUserById_user_in_sibling_workspace_returns_forbidden"/>)
    /// even though both surface the same <c>Users.OutOfScope</c> error code.
    /// </summary>
    [Fact]
    public async Task GetUserById_admin_cannot_fetch_user_with_no_workspace_assigned()
    {
        var (_, admin) = await SeedAdminInWorkspaceAsync();
        var orphan = await SeedUserWithNullWorkspaceAsync(UserRoleId);

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new GetUserByIdQuery(orphan.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal("Users.OutOfScope", result.Error.Code);
    }

    /// <summary>
    /// Seeds an Admin alone in a brand-new workspace with no subordinate users.
    /// <c>GetConnectedUserIdsAsync</c> excludes the caller (<c>m.UserId != userId</c>) and no
    /// one else shares the workspace, so the id set reaching the repository is empty and the
    /// handler's level projection (<c>isPlatformAdmin || u.RoleLevel &gt; u.CallerRoleLevel</c>)
    /// has nothing to filter. This must be a successful empty result, not an error.
    /// </summary>
    [Fact]
    public async Task GetUsers_admin_with_no_visible_users_returns_empty_list_not_error()
    {
        var (_, admin) = await SeedAdminInWorkspaceAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new GetUsersQuery());

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value!.Items);
    }

    /// <summary>
    /// Seeds three users in one workspace with emails deliberately out of insertion order
    /// ("charlie", "alice", "bob") and confirms <c>UserQueryRepository.GetUsersInWorkspacesAsync</c>'s
    /// default <c>OrderBy(u =&gt; u.Email)</c> returns them alphabetically
    /// (alice, bob, charlie) rather than in seed order. A <c>WorkspaceId</c> filter isolates
    /// the result set from other tests sharing the same container.
    /// </summary>
    [Fact]
    public async Task GetUsers_orders_results_by_email_ascending()
    {
        var workspace = await SeedWorkspaceAsync();
        var superAdmin = await SeedSuperAdminAsync();
        var suffix = Uid();
        await SeedUserWithEmailAsync(workspace.Id, $"charlie-{suffix}@test.local");
        await SeedUserWithEmailAsync(workspace.Id, $"alice-{suffix}@test.local");
        await SeedUserWithEmailAsync(workspace.Id, $"bob-{suffix}@test.local");

        await using var ctx = As(superAdmin.Id, superAdmin.Email);
        var result = await ctx.Sender.Send(new GetUsersQuery(WorkspaceId: workspace.Id, PageSize: 10000));

        Assert.True(result.IsSuccess);
        var emails = result.Value!.Items.Select(u => u.Email).ToList();
        Assert.Equal(
            [$"alice-{suffix}@test.local", $"bob-{suffix}@test.local", $"charlie-{suffix}@test.local"],
            emails);
    }

    /// <summary>
    /// Companion to <see cref="GetUsers_pagination_second_page_returns_correct_slice"/>:
    /// with exactly 3 users visible and <c>PageSize = 1</c>, requesting <c>Page = 1</c>
    /// must return exactly 1 item with <c>TotalPages = 3</c> and <c>Page = 1</c> echoed
    /// back unchanged.
    /// </summary>
    [Fact]
    public async Task GetUsers_pagination_first_page_returns_first_slice()
    {
        var workspace = await SeedWorkspaceAsync();
        var superAdmin = await SeedSuperAdminAsync();
        await SeedUserInWorkspaceAsync(workspace.Id);
        await SeedUserInWorkspaceAsync(workspace.Id);
        await SeedUserInWorkspaceAsync(workspace.Id);

        await using var ctx = As(superAdmin.Id, superAdmin.Email);
        var result = await ctx.Sender.Send(new GetUsersQuery(WorkspaceId: workspace.Id, Page: 1, PageSize: 1));

        Assert.True(result.IsSuccess);
        Assert.Single(result.Value!.Items);
        Assert.Equal(3, result.Value!.TotalPages);
        Assert.Equal(1, result.Value!.Page);
    }

    /// <summary>
    /// With exactly 3 users visible and <c>PageSize = 1</c> (3 total pages), requesting
    /// <c>Page = 5</c> — beyond the last page — must still succeed with an empty
    /// <c>Items</c> list. <c>GetUsersQueryHandler</c> only clamps <c>Page</c> up to a
    /// floor of 1 (<c>request.Page &lt; 1 ? 1 : request.Page</c>); it never clamps
    /// downward against <c>TotalPages</c>, so the echoed <c>Page</c> remains 5.
    /// </summary>
    [Fact]
    public async Task GetUsers_pagination_page_beyond_total_returns_empty_items()
    {
        var workspace = await SeedWorkspaceAsync();
        var superAdmin = await SeedSuperAdminAsync();
        await SeedUserInWorkspaceAsync(workspace.Id);
        await SeedUserInWorkspaceAsync(workspace.Id);
        await SeedUserInWorkspaceAsync(workspace.Id);

        await using var ctx = As(superAdmin.Id, superAdmin.Email);
        var result = await ctx.Sender.Send(new GetUsersQuery(WorkspaceId: workspace.Id, Page: 5, PageSize: 1));

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value!.Items);
        Assert.Equal(5, result.Value!.Page);
        Assert.Equal(3, result.Value!.TotalPages);
    }

    /// <summary>
    /// <c>GetUsersQueryHandler</c> clamps <c>PageSize</c> via
    /// <c>request.PageSize &lt; 1 ? 50 : request.PageSize &gt; 200 ? 200 : request.PageSize</c>.
    /// This exercises both boundaries: non-positive values (0, -5) fall back to the
    /// default of 50, and values above the ceiling (500) are capped at 200. The clamped
    /// value is asserted directly off the echoed <c>PagedUsersResponse.PageSize</c> — no
    /// need to seed enough users to observe the effect via row counts.
    /// </summary>
    [Theory]
    [InlineData(0, 50)]
    [InlineData(-5, 50)]
    [InlineData(500, 200)]
    public async Task GetUsers_pagesize_boundaries_are_clamped(int requestedPageSize, int expectedPageSize)
    {
        var (_, admin) = await SeedAdminInWorkspaceAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new GetUsersQuery(PageSize: requestedPageSize));

        Assert.True(result.IsSuccess);
        Assert.Equal(expectedPageSize, result.Value!.PageSize);
    }

    /// <summary>
    /// Seeds a Level-2 user with an explicit <c>FirstName</c>/<c>LastName</c> and
    /// <c>ProfilePicUrl</c> and confirms <c>GetUsersQueryHandler.ToResponse</c> maps
    /// <c>Email</c>, <c>FirstName</c>/<c>LastName</c>, <c>RoleId</c>, <c>WorkspaceId</c> and
    /// <c>ProfilePicUrl</c> onto the list item correctly — not just the
    /// <c>RoleLevel</c>/<c>IsActive</c>/<c>IsDeleted</c> fields already covered by other
    /// tests in this file.
    /// </summary>
    [Fact]
    public async Task GetUsers_returns_full_field_projection_for_list_items()
    {
        var (workspace, admin) = await SeedAdminInWorkspaceAsync();
        var user = await SeedUserInWorkspaceAsync(workspace.Id);

        await using var db = SeedDb();
        var u = await db.Users.FindAsync(user.Id);
        u!.FirstName = "Jane";
        u.LastName = "Doe";
        u.ProfilePicUrl = "https://cdn.test.local/avatars/jane.webp";
        await db.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new GetUsersQuery());

        Assert.True(result.IsSuccess);
        var row = result.Value!.Items.Single(x => x.Id == user.Id);
        Assert.Equal(user.Email, row.Email);
        Assert.Equal("Jane", row.FirstName);
        Assert.Equal("Doe", row.LastName);
        Assert.Equal(UserRoleId, row.RoleId);
        Assert.Equal(workspace.Id, row.WorkspaceId);
        Assert.Equal("https://cdn.test.local/avatars/jane.webp", row.ProfilePicUrl);
    }

    /// <summary>
    /// Seeds a user with <c>FirstName</c>/<c>LastName</c>, <c>ProfilePicUrl</c>, and several
    /// rows in the <c>SocialLinks</c> child table, then fetches it via
    /// <c>GetUserByIdQuery</c>. Together with
    /// <see cref="GetUserById_returns_full_user_including_addresses_and_profile_fields"/>
    /// (which covers Username/PhoneNumbers/DateOfBirth/Addresses), this closes out
    /// full-field-projection coverage of <c>UserResponse</c>.
    /// </summary>
    [Fact]
    public async Task GetUserById_maximal_projection_includes_social_links()
    {
        var (workspace, admin) = await SeedAdminInWorkspaceAsync();
        var user = await SeedUserInWorkspaceAsync(workspace.Id);

        await using var db = SeedDb();
        var u = await db.Users.FindAsync(user.Id);
        u!.FirstName = "Jane";
        u.LastName = "Doe";
        u.ProfilePicUrl = "https://cdn.test.local/avatars/jane.webp";
        db.SocialLinks.AddRange(
            new SocialLink { Id = Guid.NewGuid(), UserId = user.Id, Name = "Twitter", Link = "twitter.com/jane" },
            new SocialLink { Id = Guid.NewGuid(), UserId = user.Id, Name = "LinkedIn", Link = "linkedin.com/in/jane" },
            new SocialLink { Id = Guid.NewGuid(), UserId = user.Id, Name = "Pinterest", Link = "pinterest.com/jane" });
        await db.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new GetUserByIdQuery(user.Id));

        Assert.True(result.IsSuccess);
        var r = result.Value!;
        Assert.Equal("Jane", r.FirstName);
        Assert.Equal("Doe", r.LastName);
        Assert.Equal(user.Email, r.Email);
        Assert.Equal(UserRoleId, r.RoleId);
        Assert.Equal(workspace.Id, r.WorkspaceId);
        Assert.Equal("https://cdn.test.local/avatars/jane.webp", r.ProfilePicUrl);
        Assert.Equal(3, r.SocialLinks.Count);
        Assert.Contains(r.SocialLinks, s => s.Name == "Twitter" && s.Link == "twitter.com/jane");
        Assert.Contains(r.SocialLinks, s => s.Name == "LinkedIn" && s.Link == "linkedin.com/in/jane");
        Assert.Contains(r.SocialLinks, s => s.Name == "Pinterest" && s.Link == "pinterest.com/jane");
    }

    // ── Detail follows the list's level rule ─────────────────────────────────

    /// <summary>
    /// GET /users/:id applies the same level rule as GET /users: a Level-2 caller in
    /// workspace W gets <c>Users.OutOfScope</c> opening the workspace's Level-1 Admin —
    /// sharing an active membership no longer suffices when the target's level in that
    /// workspace is at or above the caller's own.
    /// </summary>
    [Fact]
    public async Task GetUserById_member_cannot_open_level1_admin_in_shared_workspace()
    {
        var (workspace, caller, admin, _, _) = await SeedWorkspaceWithLevelledMembersAsync();

        await using var ctx = As(caller.Id, caller.Email, workspaceId: workspace.Id);
        var result = await ctx.Sender.Send(new GetUserByIdQuery(admin.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal("Users.OutOfScope", result.Error.Code);
    }

    /// <summary>
    /// Equal level is hidden too — the rule is the list's strict
    /// <c>u.RoleLevel &gt; callerLevel</c> filter, so a Level-2 caller cannot open a second
    /// Level-2 User in the same workspace.
    /// </summary>
    [Fact]
    public async Task GetUserById_member_cannot_open_same_level_co_member()
    {
        var (workspace, caller, _, peer, _) = await SeedWorkspaceWithLevelledMembersAsync();

        await using var ctx = As(caller.Id, caller.Email, workspaceId: workspace.Id);
        var result = await ctx.Sender.Send(new GetUserByIdQuery(peer.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal("Users.OutOfScope", result.Error.Code);
    }

    /// <summary>
    /// A co-member whose level in the shared workspace is numerically above the caller's
    /// (a custom Level-3 role seeded in W vs the Level-2 caller) stays fetchable — the
    /// detail only hides targets at or above the caller's own level.
    /// </summary>
    [Fact]
    public async Task GetUserById_member_can_open_level3_co_member()
    {
        var (workspace, caller, _, _, level3Member) = await SeedWorkspaceWithLevelledMembersAsync();

        await using var ctx = As(caller.Id, caller.Email, workspaceId: workspace.Id);
        var result = await ctx.Sender.Send(new GetUserByIdQuery(level3Member.Id));

        Assert.True(result.IsSuccess, result.Error.Message);
        Assert.Equal(level3Member.Id, result.Value!.Id);
        Assert.Equal(3, result.Value.RoleLevel);
    }

    /// <summary>
    /// Self-lookups bypass both the connections check and the level rule — the Level-2
    /// caller can always open their own detail even though their own row is hidden from
    /// their list view.
    /// </summary>
    [Fact]
    public async Task GetUserById_self_lookup_bypasses_level_rule()
    {
        var (workspace, caller, _, _, _) = await SeedWorkspaceWithLevelledMembersAsync();

        await using var ctx = As(caller.Id, caller.Email, workspaceId: workspace.Id);
        var result = await ctx.Sender.Send(new GetUserByIdQuery(caller.Id));

        Assert.True(result.IsSuccess, result.Error.Message);
        Assert.Equal(caller.Id, result.Value!.Id);
    }

    /// <summary>
    /// Platform admins bypass the level rule wholesale — a platform admin opens the
    /// workspace's Level-1 Admin even with no shared membership.
    /// </summary>
    [Fact]
    public async Task GetUserById_platform_admin_bypasses_level_rule()
    {
        var (_, _, admin, _, _) = await SeedWorkspaceWithLevelledMembersAsync();
        var platformAdmin = await SeedSuperAdminAsync();

        await using var ctx = As(platformAdmin.Id, platformAdmin.Email);
        var result = await ctx.Sender.Send(new GetUserByIdQuery(admin.Id));

        Assert.True(result.IsSuccess, result.Error.Message);
        Assert.Equal(admin.Id, result.Value!.Id);
    }

    /// <summary>
    /// Consistency check: for the same seed, the set of ids <c>GetUsersQuery</c> returns for
    /// the Level-2 caller equals the set of ids for which <c>GetUserByIdQuery</c> succeeds —
    /// excluding the caller themself, whose self-lookup succeeds without ever appearing in
    /// their own list. List and detail now enforce one visibility rule.
    /// </summary>
    [Fact]
    public async Task GetUsers_and_GetUserById_agree_on_the_visible_set()
    {
        var (workspace, caller, admin, peer, level3Member) = await SeedWorkspaceWithLevelledMembersAsync();
        var candidateIds = new[] { caller.Id, admin.Id, peer.Id, level3Member.Id };

        await using var ctx = As(caller.Id, caller.Email, workspaceId: workspace.Id);
        var list = await ctx.Sender.Send(new GetUsersQuery());
        Assert.True(list.IsSuccess);
        var listIds = list.Value!.Items.Select(u => u.Id).OrderBy(id => id).ToList();

        var fetchableIds = new List<Guid>();
        foreach (var id in candidateIds)
        {
            if ((await ctx.Sender.Send(new GetUserByIdQuery(id))).IsSuccess)
                fetchableIds.Add(id);
        }
        fetchableIds.Remove(caller.Id);

        Assert.Equal(listIds, fetchableIds.OrderBy(id => id).ToList());
    }

    // ── Shared-workspace row choice (review fix) ─────────────────────────────

    /// <summary>
    /// Caller is Admin in workspace A and plain User in workspace B (session in A). Target U is
    /// a higher-level member of B and holds a Personal workspace P the caller isn't in. Both
    /// GetUsers and GetUserById must fill U's row from the *shared* workspace B — never from P.
    /// </summary>
    [Fact]
    public async Task GetUsers_row_shows_shared_workspace_never_an_unshared_one()
    {
        var (caller, workspaceA, workspaceB, level3Role) = await SeedCallerInTwoWorkspacesAsync();
        var personalP = new Workspace { Id = Guid.NewGuid(), Name = $"P-{Uid()}" };
        var targetId = Guid.NewGuid();
        var target = new User
        {
            Id = targetId, Email = $"u-{Uid()}@test.local", PasswordHash = "x",
            LastWorkspaceId = personalP.Id, IsActive = true,
            Mfa = new MfaSettings { UserId = targetId },
            Notifications = new NotificationSettings { UserId = targetId }
        };
        await using var db = SeedDb();
        db.Workspaces.Add(personalP);
        db.Users.Add(target);
        db.WorkspaceMemberships.AddRange(
            new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = targetId, WorkspaceId = workspaceB.Id,
                RoleId = level3Role.Id, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            },
            new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = targetId, WorkspaceId = personalP.Id,
                RoleId = AdminRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow.AddSeconds(1),
            });
        await db.SaveChangesAsync();

        // U's level in B (3) > caller's level in B (2) — visible; row comes from B.
        await using var ctx = As(caller.Id, caller.Email, workspaceId: workspaceA.Id);
        var list = await ctx.Sender.Send(new GetUsersQuery(WorkspaceId: workspaceB.Id, PageSize: 200));
        Assert.True(list.IsSuccess);
        var row = list.Value!.Items.SingleOrDefault(u => u.Id == targetId);
        Assert.NotNull(row);
        Assert.Equal(workspaceB.Id, row!.WorkspaceId);
        Assert.Equal(level3Role.Id, row.RoleId);
        Assert.Equal(3, row.RoleLevel);

        var detail = await ctx.Sender.Send(new GetUserByIdQuery(targetId));
        Assert.True(detail.IsSuccess);
        Assert.Equal(workspaceB.Id, detail.Value!.WorkspaceId);
        Assert.Equal(level3Role.Id, detail.Value.RoleId);
        Assert.Equal(3, detail.Value.RoleLevel);
    }

    /// <summary>
    /// Same setup: U is hidden when U's level in the shared workspace is at or below the
    /// caller's level there, and visible when strictly higher — levels are compared inside the
    /// same workspace, never across different ones.
    /// </summary>
    [Fact]
    public async Task GetUsers_level_filter_compares_within_the_shared_workspace()
    {
        var (caller, workspaceA, workspaceB, level3Role) = await SeedCallerInTwoWorkspacesAsync();
        var hiddenId = Guid.NewGuid();   // Admin (1) in B — 1 <= caller's 2 in B → hidden
        var visibleId = Guid.NewGuid();  // Level 3 in B   — 3 > caller's 2 in B   → visible
        var hidden = new User
        {
            Id = hiddenId, Email = $"h-{Uid()}@test.local", PasswordHash = "x", IsActive = true,
            Mfa = new MfaSettings { UserId = hiddenId },
            Notifications = new NotificationSettings { UserId = hiddenId }
        };
        var visible = new User
        {
            Id = visibleId, Email = $"v-{Uid()}@test.local", PasswordHash = "x", IsActive = true,
            Mfa = new MfaSettings { UserId = visibleId },
            Notifications = new NotificationSettings { UserId = visibleId }
        };
        await using var db = SeedDb();
        db.Users.AddRange(hidden, visible);
        db.WorkspaceMemberships.AddRange(
            new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = hiddenId, WorkspaceId = workspaceB.Id,
                RoleId = AdminRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            },
            new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = visibleId, WorkspaceId = workspaceB.Id,
                RoleId = level3Role.Id, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            });
        await db.SaveChangesAsync();

        await using var ctx = As(caller.Id, caller.Email, workspaceId: workspaceA.Id);
        var result = await ctx.Sender.Send(new GetUsersQuery(WorkspaceId: workspaceB.Id, PageSize: 200));

        Assert.True(result.IsSuccess);
        Assert.DoesNotContain(result.Value!.Items, u => u.Id == hiddenId);
        Assert.Contains(result.Value!.Items, u => u.Id == visibleId);
    }

    /// <summary>
    /// Platform admins are unaffected by the shared-workspace restriction: viewing a user with
    /// no workspace in common fills the row from that user's oldest active membership.
    /// </summary>
    [Fact]
    public async Task GetUserById_platform_admin_sees_oldest_membership_for_unshared_user()
    {
        var superAdmin = await SeedSuperAdminAsync();
        var workspaceB = new Workspace { Id = Guid.NewGuid(), Name = $"B-{Uid()}" };
        var personalP = new Workspace { Id = Guid.NewGuid(), Name = $"P-{Uid()}" };
        var targetId = Guid.NewGuid();
        var target = new User
        {
            Id = targetId, Email = $"u-{Uid()}@test.local", PasswordHash = "x",
            IsActive = true,
            Mfa = new MfaSettings { UserId = targetId },
            Notifications = new NotificationSettings { UserId = targetId }
        };
        await using var db = SeedDb();
        db.Workspaces.AddRange(workspaceB, personalP);
        db.Users.Add(target);
        db.WorkspaceMemberships.AddRange(
            new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = targetId, WorkspaceId = workspaceB.Id,
                RoleId = AdminRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            },
            new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = targetId, WorkspaceId = personalP.Id,
                RoleId = UserRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow.AddSeconds(1),
            });
        await db.SaveChangesAsync();

        await using var ctx = As(superAdmin.Id, superAdmin.Email);
        var result = await ctx.Sender.Send(new GetUserByIdQuery(targetId));

        Assert.True(result.IsSuccess);
        Assert.Equal(workspaceB.Id, result.Value!.WorkspaceId);
        Assert.Equal(AdminRoleId, result.Value.RoleId);
        Assert.Equal(1, result.Value.RoleLevel);
    }

    /// <summary>
    /// Caller holding an Admin membership in A and a User membership in B; returns the caller
    /// plus both workspaces and a custom level-3 role belonging to B.
    /// </summary>
    private async Task<(User Caller, Workspace WorkspaceA, Workspace WorkspaceB, Role Level3Role)>
        SeedCallerInTwoWorkspacesAsync()
    {
        var workspaceA = new Workspace { Id = Guid.NewGuid(), Name = $"A-{Uid()}" };
        var workspaceB = new Workspace { Id = Guid.NewGuid(), Name = $"B-{Uid()}" };
        var callerId = Guid.NewGuid();
        var caller = new User
        {
            Id = callerId, Email = $"adm-{Uid()}@test.local", PasswordHash = "x",
            LastWorkspaceId = workspaceA.Id, IsActive = true,
            Mfa = new MfaSettings { UserId = callerId },
            Notifications = new NotificationSettings { UserId = callerId }
        };
        var level3Role = new Role
        {
            Id = Guid.NewGuid(), Name = $"L3-{Uid()}", Level = 3, WorkspaceId = workspaceB.Id
        };
        await using var db = SeedDb();
        db.Workspaces.AddRange(workspaceA, workspaceB);
        db.Users.Add(caller);
        db.Roles.Add(level3Role);
        db.WorkspaceMemberships.AddRange(
            new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = callerId, WorkspaceId = workspaceA.Id,
                RoleId = AdminRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            },
            new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = callerId, WorkspaceId = workspaceB.Id,
                RoleId = UserRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            });
        await db.SaveChangesAsync();
        return (caller, workspaceA, workspaceB, level3Role);
    }

    // ── Private seed helpers ──────────────────────────────────────────────────

    /// <summary>Seeds a Workspace plus a Level-1 Admin user assigned to it, with a matching
    /// <see cref="WorkspaceMembership"/> row — GetUsersQuery's "connections" scope for a
    /// non-SuperAdmin caller is membership-based, not WorkspaceId-based, so every seeded user
    /// this admin should be able to see needs an actual membership in the same workspace.</summary>
    private async Task<(Workspace Workspace, User Admin)> SeedAdminInWorkspaceAsync()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"T-{Uid()}" };
        var adminId = Guid.NewGuid();
        var admin = new User
        {
            Id = adminId,
            Email = $"admin-{Uid()}@test.local",
            PasswordHash = "x",
            LastWorkspaceId = workspace.Id,
            IsActive = true,
            Mfa = new MfaSettings { UserId = adminId },
            Notifications = new NotificationSettings { UserId = adminId }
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

    /// <summary>Seeds a standalone Workspace with no users.</summary>
    private async Task<Workspace> SeedWorkspaceAsync()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"T-{Uid()}" };
        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        await db.SaveChangesAsync();
        return workspace;
    }

    /// <summary>Seeds a platform-admin user (<c>IsPlatformAdmin</c>) with no workspace assignment.</summary>
    private async Task<User> SeedSuperAdminAsync()
    {
        var saId = Guid.NewGuid();
        var sa = new User
        {
            Id = saId,
            Email = $"sa-{Uid()}@test.local",
            PasswordHash = "x",
            IsPlatformAdmin = true,
            IsActive = true,
            Mfa = new MfaSettings { UserId = saId },
            Notifications = new NotificationSettings { UserId = saId }
        };
        await using var db = SeedDb();
        db.Users.Add(sa);
        await db.SaveChangesAsync();
        return sa;
    }

    /// <summary>Seeds a Level-2 standard user assigned to the given workspace, plus a matching
    /// <see cref="WorkspaceMembership"/> — see <see cref="SeedAdminInWorkspaceAsync"/>.</summary>
    private async Task<User> SeedUserInWorkspaceAsync(Guid workspaceId)
    {
        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            Email = $"usr-{Uid()}@test.local",
            PasswordHash = "x",
            LastWorkspaceId = workspaceId,
            IsActive = true,
            Mfa = new MfaSettings { UserId = userId },
            Notifications = new NotificationSettings { UserId = userId }
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = userId, WorkspaceId = workspaceId,
            RoleId = UserRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
        return user;
    }

    /// <summary>Seeds a user with an explicitly chosen role and workspace, plus a matching
    /// <see cref="WorkspaceMembership"/> — see <see cref="SeedAdminInWorkspaceAsync"/>.</summary>
    private async Task<User> SeedUserWithRoleAsync(Guid roleId, Guid workspaceId)
    {
        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            Email = $"u-{Uid()}@test.local",
            PasswordHash = "x",
            LastWorkspaceId = workspaceId,
            IsActive = true,
            Mfa = new MfaSettings { UserId = userId },
            Notifications = new NotificationSettings { UserId = userId }
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = userId, WorkspaceId = workspaceId,
            RoleId = roleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
        return user;
    }

    /// <summary>
    /// Seeds a user with no <c>WorkspaceMembership</c> rows — an orphaned account, used to
    /// exercise the repository's membership-existence filter and the handlers' treatment of
    /// membership-less users.
    /// </summary>
    private async Task<User> SeedUserWithNullWorkspaceAsync(Guid roleId)
    {
        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            Email = $"orphan-{Uid()}@test.local",
            PasswordHash = "x",
            IsActive = true,
            Mfa = new MfaSettings { UserId = userId },
            Notifications = new NotificationSettings { UserId = userId }
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    /// <summary>Seeds a Level-2 user in the given workspace with an explicit, caller-chosen email,
    /// plus a matching <see cref="WorkspaceMembership"/> — see <see cref="SeedAdminInWorkspaceAsync"/>.</summary>
    private async Task<User> SeedUserWithEmailAsync(Guid workspaceId, string email)
    {
        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            Email = email,
            PasswordHash = "x",
            LastWorkspaceId = workspaceId,
            IsActive = true,
            Mfa = new MfaSettings { UserId = userId },
            Notifications = new NotificationSettings { UserId = userId }
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = userId, WorkspaceId = workspaceId,
            RoleId = UserRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
        return user;
    }

    /// <summary>Seeds workspace W with four members for the detail-visibility matrix: a
    /// Level-2 User caller, a Level-1 Admin, a second Level-2 User, and a member holding a
    /// custom Level-3 role created inside W.</summary>
    private async Task<(Workspace Workspace, User Caller, User Admin, User Peer, User Level3Member)>
        SeedWorkspaceWithLevelledMembersAsync()
    {
        var workspace = await SeedWorkspaceAsync();
        var level3Role = new Role
        {
            Id = Guid.NewGuid(), Name = $"L3-{Uid()}", Level = 3, WorkspaceId = workspace.Id
        };
        await using var db = SeedDb();
        db.Roles.Add(level3Role);
        await db.SaveChangesAsync();

        var caller = await SeedUserWithRoleAsync(UserRoleId, workspace.Id);
        var admin = await SeedUserWithRoleAsync(AdminRoleId, workspace.Id);
        var peer = await SeedUserWithRoleAsync(UserRoleId, workspace.Id);
        var level3Member = await SeedUserWithRoleAsync(level3Role.Id, workspace.Id);
        return (workspace, caller, admin, peer, level3Member);
    }
}
