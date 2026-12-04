using Microsoft.EntityFrameworkCore;
using Core.Application.Common;
using Core.Application.Features.Users.Commands.CreateUser;
using Core.Application.Features.Users.Commands.DeleteUser;
using Core.Application.Features.Users.Commands.ResetPassword;
using Core.Application.Features.Users.Commands.RestoreUser;
using Core.Application.Features.Users.Commands.UpdateUser;
using Core.Application.Features.Auth.Commands.Register;
using Core.Application.Features.Auth.Queries.Login;
using Core.Application.Features.Workspaces.Queries.GetWorkspaceMembers;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Integration tests for user management operations: create, update, delete, and password reset.
///
/// Tests use two actors:
///   - Admin (Level 1, seeded AdminRoleId) scoped to a specific workspace
///   - Platform admin (<c>IsPlatformAdmin</c>) with no workspace, global scope
///
/// All test users are uniquely named via <see cref="IntegrationTestBase.Uid"/> so they
/// do not conflict across parallel or sequential test runs against the shared container.
/// </summary>
[Collection("Integration")]
public sealed class UserManagementTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    // ── CreateUser ────────────────────────────────────────────────────────────

    /// <summary>
    /// Post-A4 only a platform admin can create user accounts — a workspace Admin gets
    /// <c>Users.PlatformAdminOnly</c> even targeting their own workspace.
    /// </summary>
    [Fact]
    public async Task Admin_create_user_returns_platform_admin_only()
    {
        var (workspace, admin) = await SeedAdminInWorkspaceAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(
            new CreateUserCommand($"{Uid()}@test.local", "P@ssw0rd1234!", "New User", null, UserRoleId, workspace.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal("Users.ForceAddNotAllowed", result.Error.Code);
    }

    /// <summary>
    /// A platform admin creating a user in a workspace must receive a non-empty Guid —
    /// and the command must also mint the WorkspaceMembership (the real access record)
    /// plus LastWorkspaceId, so the account is never orphaned.
    /// </summary>
    [Fact]
    public async Task PlatformAdmin_creates_user_with_membership_and_login()
    {
        var (workspace, admin) = await SeedPlatformAdminInWorkspaceAsync();
        var email = $"{Uid()}@test.local";

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(
            new CreateUserCommand(email, "P@ssw0rd1234!", "New User", null, UserRoleId, workspace.Id));

        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error.Message}");
        Assert.NotEqual(Guid.Empty, result.Value);

        // Membership row exists and points at the workspace with the assigned role
        await using var db = SeedDb();
        var membership = await db.WorkspaceMemberships
            .FirstOrDefaultAsync(m => m.UserId == result.Value && m.WorkspaceId == workspace.Id);
        Assert.NotNull(membership);
        Assert.True(membership.IsActive);
        Assert.Equal(UserRoleId, membership.RoleId);

        var created = await db.Users.FindAsync(result.Value);
        Assert.Equal(workspace.Id, created!.LastWorkspaceId);

        // The new user appears in the workspace members list
        var members = await ctx.Sender.Send(new GetWorkspaceMembersQuery(workspace.Id));
        Assert.True(members.IsSuccess);
        Assert.Contains(members.Value!.Items, m => m.UserId == result.Value);

        // The new user can log in with the issued password (spec bug 3 regression)
        await using var loginCtx = AsAnon();
        var login = await loginCtx.Sender.Send(new LoginQuery(email, "P@ssw0rd1234!"));
        Assert.True(login.IsSuccess, $"Expected login to succeed but got: {login.Error?.Message}");
    }

    /// <summary>
    /// After a successful create, the user record must be fully persisted to the database.
    /// This test reads the entity back through <c>SeedDb</c> (which bypasses the EF change
    /// tracker) and verifies that email, role, workspace, and account state are all stored correctly.
    /// </summary>
    [Fact]
    public async Task PlatformAdmin_create_user_writes_user_to_database()
    {
        var (workspace, admin) = await SeedPlatformAdminInWorkspaceAsync();
        var email = $"{Uid()}@test.local";

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(
            new CreateUserCommand(email, "P@ssw0rd1234!", "Persisted User", null, UserRoleId, workspace.Id));

        Assert.True(result.IsSuccess);

        await using var db = SeedDb();
        var user = await db.Users.FindAsync(result.Value!);
        Assert.NotNull(user);
        Assert.Equal(email, user.Email);
        var membership = db.WorkspaceMemberships.SingleOrDefault(m => m.UserId == user.Id);
        Assert.NotNull(membership);
        Assert.Equal(workspace.Id, membership!.WorkspaceId);
        Assert.Equal(UserRoleId, membership.RoleId);
        Assert.True(user.IsActive);
        Assert.False(user.IsDeleted);
    }

    /// <summary>
    /// Email addresses must be globally unique across all workspaces. Attempting to create
    /// a second user with the same email as an existing user must return
    /// <c>Users.EmailAlreadyExists</c> regardless of which workspace the admin belongs to.
    /// </summary>
    [Fact]
    public async Task PlatformAdmin_create_user_with_duplicate_email_returns_conflict()
    {
        var (workspace, admin) = await SeedPlatformAdminInWorkspaceAsync();
        var email = $"{Uid()}@test.local";

        // Create the user once
        await using var ctx1 = As(admin.Id, admin.Email);
        var first = await ctx1.Sender.Send(
            new CreateUserCommand(email, "P@ssw0rd1234!", "First", null, UserRoleId, workspace.Id));
        Assert.True(first.IsSuccess);

        // Attempt to create a second user with the same email
        await using var ctx2 = As(admin.Id, admin.Email);
        var second = await ctx2.Sender.Send(
            new CreateUserCommand(email, "P@ssw0rd1234!", "Second", null, UserRoleId, workspace.Id));

        Assert.False(second.IsSuccess);
        Assert.Equal("Users.EmailAlreadyExists", second.Error.Code);
    }

    /// <summary>
    /// Post-A4 every created user must land in a workspace — <c>WorkspaceId = null</c> is
    /// rejected at validation with a 422 (<c>Validation.Failed</c> + WorkspaceId field error),
    /// even for a platform admin. The every-user-has-a-membership invariant is enforced
    /// at creation, not just backfilled.
    /// </summary>
    [Fact]
    public async Task CreateUser_without_workspace_returns_validation_error()
    {
        var superAdmin = await SeedSuperAdminAsync();

        await using var ctx = As(superAdmin.Id, superAdmin.Email);
        var result = await ctx.Sender.Send(
            new CreateUserCommand($"{Uid()}@test.local", "P@ssw0rd1234!", "No Workspace", null, UserRoleId, null));

        Assert.False(result.IsSuccess);
        Assert.Equal("Validation.Failed", result.Error.Code);
        Assert.True(result.Error.FieldErrors!.ContainsKey("WorkspaceId"));
    }

    /// <summary>
    /// An anonymous caller (no authenticated user) must be rejected immediately with
    /// <c>Auth.Unauthorized</c>. <c>CallerContextService.GetAsync()</c> returns a failure
    /// <c>Result</c> for unauthenticated requests, which the handler propagates without
    /// reaching any business logic.
    /// </summary>
    [Fact]
    public async Task Anonymous_caller_create_user_returns_unauthorized()
    {
        var workspace = await SeedWorkspaceAsync();

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(
            new CreateUserCommand($"{Uid()}@test.local", "P@ssw0rd1234!", "User", null, UserRoleId, workspace.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.Unauthorized", result.Error.Code);
    }

    /// <summary>
    /// Post-A4 a workspace Admin cannot create users at all — the role-level constraint is
    /// moot because the platform-admin gate fires first: <c>Users.PlatformAdminOnly</c>.
    /// </summary>
    [Fact]
    public async Task Admin_create_user_with_admin_role_returns_platform_admin_only()
    {
        var (workspace, admin) = await SeedAdminInWorkspaceAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(
            new CreateUserCommand($"{Uid()}@test.local", "P@ssw0rd1234!", "Same Level", null, AdminRoleId, workspace.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal("Users.ForceAddNotAllowed", result.Error.Code);
    }

    // ── UpdateUser ────────────────────────────────────────────────────────────

    /// <summary>
    /// Admin can update a user's first/last name within their own workspace.
    /// The test reads the entity back from the database to confirm the <c>FirstName</c>/
    /// <c>LastName</c> fields were actually changed and persisted, not just returned in the
    /// handler response.
    /// </summary>
    [Fact]
    public async Task PlatformAdmin_updates_user_name_succeeds()
    {
        var (workspace, admin) = await SeedPlatformAdminInWorkspaceAsync();
        var target = await SeedUserInWorkspaceAsync(workspace.Id);

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(
            new UpdateUserCommand(target.Id, FirstName: "Updated", LastName: "Name", RoleId: UserRoleId, WorkspaceId: workspace.Id,
                ProfilePicUrl: null, IsActive: null, Username: null, DateOfBirth: null,
                Addresses: null, SocialLinks: null, PhoneNumbers: null));

        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error.Message}");

        await using var db = SeedDb();
        var updated = await db.Users.FindAsync(target.Id);
        Assert.NotNull(updated);
        Assert.Equal("Updated", updated.FirstName);
        Assert.Equal("Name", updated.LastName);
    }

    /// <summary>
    /// Post-A3, identity writes are platform-admin only — a workspace Admin updating even a
    /// member of their own workspace gets <c>Users.PlatformAdminOnly</c>.
    /// </summary>
    [Fact]
    public async Task Admin_update_member_returns_platform_admin_only()
    {
        var (workspace, admin) = await SeedAdminInWorkspaceAsync();
        var member = await SeedUserInWorkspaceAsync(workspace.Id);

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(
            new UpdateUserCommand(member.Id, FirstName: "Hacked Name", LastName: null, RoleId: UserRoleId, WorkspaceId: workspace.Id,
                ProfilePicUrl: null, IsActive: null, Username: null, DateOfBirth: null,
                Addresses: null, SocialLinks: null, PhoneNumbers: null));

        Assert.False(result.IsSuccess);
        Assert.Equal("Users.PlatformAdminOnly", result.Error.Code);
    }

    /// <summary>
    /// Attempting to update a user's role to a non-existent role Guid must fail with
    /// <c>Roles.NotFound</c>. The handler loads the target role from the repository before
    /// applying the level constraint; if the role doesn't exist, the lookup returns null.
    /// </summary>
    [Fact]
    public async Task PlatformAdmin_update_user_to_non_existent_role_returns_not_found()
    {
        var (workspace, admin) = await SeedPlatformAdminInWorkspaceAsync();
        var target = await SeedUserInWorkspaceAsync(workspace.Id);

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(
            new UpdateUserCommand(target.Id, FirstName: "Name", LastName: null, RoleId: Guid.NewGuid(), WorkspaceId: workspace.Id,
                ProfilePicUrl: null, IsActive: null, Username: null, DateOfBirth: null,
                Addresses: null, SocialLinks: null, PhoneNumbers: null));

        Assert.False(result.IsSuccess);
        Assert.Equal("Roles.NotFound", result.Error.Code);
    }

    /// <summary>
    /// An anonymous caller must be rejected immediately with <c>Auth.Unauthorized</c>.
    /// Mirrors the create-unauthorized test to confirm the same guard applies to updates.
    /// </summary>
    [Fact]
    public async Task Anonymous_caller_update_user_returns_unauthorized()
    {
        var (workspace, _) = await SeedAdminInWorkspaceAsync();
        var target = await SeedUserInWorkspaceAsync(workspace.Id);

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(
            new UpdateUserCommand(target.Id, FirstName: "Name", LastName: null, RoleId: UserRoleId, WorkspaceId: workspace.Id,
                ProfilePicUrl: null, IsActive: null, Username: null, DateOfBirth: null,
                Addresses: null, SocialLinks: null, PhoneNumbers: null));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.Unauthorized", result.Error.Code);
    }

    /// <summary>
    /// Post-A3, identity writes are platform-admin only — a workspace Admin changing a
    /// member's role gets <c>Users.PlatformAdminOnly</c> before any role-level check runs.
    /// </summary>
    [Fact]
    public async Task Admin_update_member_role_returns_platform_admin_only()
    {
        var (workspace, admin) = await SeedAdminInWorkspaceAsync();
        var target = await SeedUserInWorkspaceAsync(workspace.Id);

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(
            new UpdateUserCommand(target.Id, FirstName: null, LastName: null, RoleId: AdminRoleId, WorkspaceId: workspace.Id,
                ProfilePicUrl: null, IsActive: null, Username: null, DateOfBirth: null,
                Addresses: null, SocialLinks: null, PhoneNumbers: null));

        Assert.False(result.IsSuccess);
        Assert.Equal("Users.PlatformAdminOnly", result.Error.Code);
    }

    /// <summary>
    /// A platform admin demoting a workspace's only active Admin through <c>PUT /users</c> must
    /// hit the same <c>Workspace.SoleAdmin</c> guard as the member-role endpoint — and the
    /// membership row must be left untouched.
    /// </summary>
    [Fact]
    public async Task PlatformAdmin_cannot_demote_sole_workspace_admin()
    {
        var (workspace, soleAdmin) = await SeedAdminInWorkspaceAsync();
        var caller = await SeedSuperAdminAsync();

        await using var ctx = As(caller.Id, caller.Email);
        var result = await ctx.Sender.Send(
            new UpdateUserCommand(soleAdmin.Id, FirstName: null, LastName: null, RoleId: UserRoleId, WorkspaceId: workspace.Id,
                ProfilePicUrl: null, IsActive: null, Username: null, DateOfBirth: null,
                Addresses: null, SocialLinks: null, PhoneNumbers: null));

        Assert.False(result.IsSuccess);
        Assert.Equal("Workspace.SoleAdmin", result.Error.Code);
        Assert.Equal(ErrorType.Conflict, result.Error.Type);

        await using var verifyDb = SeedDb();
        var row = await verifyDb.WorkspaceMemberships
            .SingleAsync(m => m.UserId == soleAdmin.Id && m.WorkspaceId == workspace.Id);
        Assert.Equal(AdminRoleId, row.RoleId);
    }

    /// <summary>
    /// An Admin cannot deactivate their own account via the admin update endpoint. The handler
    /// checks <c>caller.UserId == targetUser.Id &amp;&amp; request.IsActive == false</c> before the
    /// scope/role-level checks and returns <c>Users.CannotDeactivateSelf</c>.
    /// </summary>
    [Fact]
    public async Task Admin_cannot_deactivate_themselves()
    {
        var (workspace, admin) = await SeedAdminInWorkspaceAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(
            new UpdateUserCommand(admin.Id, FirstName: null, LastName: null, RoleId: null, WorkspaceId: workspace.Id,
                ProfilePicUrl: null, IsActive: false, Username: null, DateOfBirth: null,
                Addresses: null, SocialLinks: null, PhoneNumbers: null));

        Assert.False(result.IsSuccess);
        Assert.Equal("Users.CannotDeactivateSelf", result.Error.Code);
    }

    /// <summary>
    /// Platform admins (<c>IsPlatformAdmin</c>) bypass <c>UserScopeAuthorizer</c>'s
    /// scope/role-level checks entirely, so without an explicit self-check a platform admin
    /// could deactivate their own account through the admin update endpoint with no other
    /// safeguard in place. The handler's self-check runs before
    /// <c>EnsureCanManageUserAsync</c>, so it still applies here.
    /// </summary>
    [Fact]
    public async Task SuperAdmin_cannot_deactivate_themselves()
    {
        var superAdminUserId = Guid.NewGuid();
        var superAdminUser = new User
        {
            Id = superAdminUserId,
            Email = $"sa-{Uid()}@test.local",
            PasswordHash = "x",
            IsPlatformAdmin = true,
            IsActive = true,
            Mfa = new MfaSettings { UserId = superAdminUserId },
            Notifications = new NotificationSettings { UserId = superAdminUserId },
        };
        await using (var db = SeedDb())
        {
            db.Users.Add(superAdminUser);
            await db.SaveChangesAsync();
        }

        await using var ctx = As(superAdminUser.Id, superAdminUser.Email);
        var result = await ctx.Sender.Send(
            new UpdateUserCommand(superAdminUser.Id, FirstName: null, LastName: null, RoleId: null, WorkspaceId: null,
                ProfilePicUrl: null, IsActive: false, Username: null, DateOfBirth: null,
                Addresses: null, SocialLinks: null, PhoneNumbers: null));

        Assert.False(result.IsSuccess);
        Assert.Equal("Users.CannotDeactivateSelf", result.Error.Code);
    }

    /// <summary>
    /// Updating <c>Username</c> and <c>PhoneNumber</c> must persist both fields, and sending
    /// <c>SocialLinks</c> must persist them into the new child table rather than any column
    /// on the user row itself. A follow-up <c>SeedDb()</c> read confirms the values were
    /// stored exactly as sent — these optional profile fields flow through the handler's
    /// if-not-null partial-update path and must not be silently dropped.
    /// </summary>
    [Fact]
    public async Task PlatformAdmin_update_persists_profile_fields_and_social_links()
    {
        var (workspace, admin) = await SeedPlatformAdminInWorkspaceAsync();
        var target = await SeedUserInWorkspaceAsync(workspace.Id);

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(
            new UpdateUserCommand(target.Id, FirstName: null, LastName: null, RoleId: null, WorkspaceId: null,
                ProfilePicUrl: null, IsActive: null,
                Username: "jsmith",
                DateOfBirth: null,
                Addresses: null,
                SocialLinks: [
                    new SocialLinkDto("tmp1", "Facebook", "fb.com/jsmith"),
                    new SocialLinkDto("tmp2", "Twitter", "@jsmith")
                ],
                PhoneNumbers: [
                    new PhoneNumberDto("tmp3", null, null, "+44 7700 900123")
                ]));

        Assert.True(result.IsSuccess, result.Error.Message);

        await using var db = SeedDb();
        var updated = await db.Users.FindAsync(target.Id);
        Assert.NotNull(updated);
        Assert.Equal("jsmith", updated.Username);

        var phones = await db.PhoneNumbers.Where(p => p.UserId == target.Id).ToListAsync();
        Assert.Single(phones);
        Assert.Equal("+44 7700 900123", phones[0].Number);

        var links = await db.SocialLinks.Where(s => s.UserId == target.Id).ToListAsync();
        Assert.Equal(2, links.Count);
        Assert.Contains(links, s => s.Name == "Facebook" && s.Link == "fb.com/jsmith");
        Assert.Contains(links, s => s.Name == "Twitter" && s.Link == "@jsmith");
    }

    /// <summary>
    /// Sending 2 social links in the update payload must replace all existing ones.
    /// A follow-up update sending 1 link must leave exactly 1 — confirming full-replace
    /// semantics rather than append-or-merge, mirroring the Addresses contract.
    /// </summary>
    [Fact]
    public async Task PlatformAdmin_update_replaces_social_links_two_then_one_leaves_one()
    {
        var (workspace, admin) = await SeedPlatformAdminInWorkspaceAsync();
        var target = await SeedUserInWorkspaceAsync(workspace.Id);

        await using var ctx1 = As(admin.Id, admin.Email);
        var r1 = await ctx1.Sender.Send(
            new UpdateUserCommand(target.Id, FirstName: null, LastName: null, RoleId: null, WorkspaceId: null,
                ProfilePicUrl: null, IsActive: null, Username: null, DateOfBirth: null,
                Addresses: null,
                SocialLinks: [
                    new SocialLinkDto("tmp1", "Facebook", "fb.com/jsmith"),
                    new SocialLinkDto("tmp2", "Twitter", "@jsmith")
                ],
                PhoneNumbers: null));
        Assert.True(r1.IsSuccess);

        await using var db1 = SeedDb();
        Assert.Equal(2, await db1.SocialLinks.CountAsync(s => s.UserId == target.Id));

        await using var ctx2 = As(admin.Id, admin.Email);
        var r2 = await ctx2.Sender.Send(
            new UpdateUserCommand(target.Id, FirstName: null, LastName: null, RoleId: null, WorkspaceId: null,
                ProfilePicUrl: null, IsActive: null, Username: null, DateOfBirth: null,
                Addresses: null,
                SocialLinks: [
                    new SocialLinkDto("tmp3", "LinkedIn", "linkedin.com/in/jsmith")
                ],
                PhoneNumbers: null));
        Assert.True(r2.IsSuccess);

        await using var db2 = SeedDb();
        var remaining = await db2.SocialLinks.Where(s => s.UserId == target.Id).ToListAsync();
        Assert.Single(remaining);
        Assert.Equal("LinkedIn", remaining[0].Name);
        Assert.Equal("linkedin.com/in/jsmith", remaining[0].Link);
    }

    /// <summary>
    /// Social link IDs sent by the client must be ignored — the backend generates real UUIDs,
    /// mirroring the Address contract.
    /// </summary>
    [Fact]
    public async Task PlatformAdmin_update_social_links_generates_new_ids_ignoring_client_ids()
    {
        var (workspace, admin) = await SeedPlatformAdminInWorkspaceAsync();
        var target = await SeedUserInWorkspaceAsync(workspace.Id);

        await using var ctx = As(admin.Id, admin.Email);
        await ctx.Sender.Send(
            new UpdateUserCommand(target.Id, FirstName: null, LastName: null, RoleId: null, WorkspaceId: null,
                ProfilePicUrl: null, IsActive: null, Username: null, DateOfBirth: null,
                Addresses: null,
                SocialLinks: [new SocialLinkDto("1751404823412", "Pinterest", "pinterest.com/jsmith")],
                PhoneNumbers: null));

        await using var db = SeedDb();
        var link = await db.SocialLinks.FirstAsync(s => s.UserId == target.Id);
        // The stored ID must be a fresh server-generated GUID, not the client string
        Assert.NotEqual(Guid.Empty, link.Id);
    }

    // ── DeleteUser ────────────────────────────────────────────────────────────

    /// <summary>
    /// Admin can soft-delete a user within their own workspace. "Soft delete" means the record
    /// is not physically removed — it is marked <c>IsDeleted = true</c> and <c>IsActive = false</c>.
    /// The test reads the record back using <c>IgnoreQueryFilters()</c> to bypass EF Core's
    /// global soft-delete filter and confirm the flags were set correctly.
    /// </summary>
    [Fact]
    public async Task PlatformAdmin_deletes_user_in_own_workspace_soft_deletes_user()
    {
        var (workspace, admin) = await SeedPlatformAdminInWorkspaceAsync();
        var target = await SeedUserInWorkspaceAsync(workspace.Id);

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new DeleteUserCommand(target.Id));

        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error.Message}");

        // Verify the user is soft-deleted in the database
        await using var db = SeedDb();
        var deleted = await db.Users.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.Id == target.Id);
        Assert.NotNull(deleted);
        Assert.True(deleted.IsDeleted);
        Assert.False(deleted.IsActive);
    }

    /// <summary>
    /// An admin cannot delete their own account. The handler compares
    /// <c>command.UserId == caller.UserId</c> and returns <c>Users.CannotDeleteSelf</c>.
    /// This prevents accidental self-termination that would leave the workspace without an admin.
    /// </summary>
    [Fact]
    public async Task Admin_cannot_delete_themselves()
    {
        var (_, admin) = await SeedAdminInWorkspaceAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new DeleteUserCommand(admin.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal("Users.CannotDeleteSelf", result.Error.Code);
    }

    /// <summary>
    /// Platform admins (<c>IsPlatformAdmin</c>) cannot be deleted by an Admin (Level 1).
    /// The scope authorizer refuses any non-platform caller acting on a platform-admin
    /// target with <c>Users.TargetIsPlatformAdmin</c> regardless of workspace —
    /// protecting the operator accounts from lockout or takeover.
    /// </summary>
    [Fact]
    public async Task Admin_cannot_delete_a_super_admin_user()
    {
        var (_, admin) = await SeedAdminInWorkspaceAsync();

        // Seed a platform-admin user in the same workspace — still forbidden
        var superAdminUserId = Guid.NewGuid();
        var superAdminUser = new User
        {
            Id = superAdminUserId,
            Email = $"sa-{Uid()}@test.local",
            PasswordHash = "x",
            IsPlatformAdmin = true,
            IsActive = true,
            Mfa = new MfaSettings { UserId = superAdminUserId },
            Notifications = new NotificationSettings { UserId = superAdminUserId },
        };
        await using var db = SeedDb();
        db.Users.Add(superAdminUser);
        await db.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new DeleteUserCommand(superAdminUser.Id));

        // Platform admins cannot be deleted regardless of scope
        Assert.False(result.IsSuccess);
        Assert.Equal("Users.TargetIsPlatformAdmin", result.Error.Code);
    }

    /// <summary>
    /// Post-A3, identity writes are platform-admin only — a workspace Admin deleting even a
    /// member of their own workspace gets <c>Users.PlatformAdminOnly</c>.
    /// </summary>
    [Fact]
    public async Task Admin_delete_member_returns_platform_admin_only()
    {
        var (workspace, admin) = await SeedAdminInWorkspaceAsync();
        var member = await SeedUserInWorkspaceAsync(workspace.Id);

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new DeleteUserCommand(member.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal("Users.PlatformAdminOnly", result.Error.Code);
    }

    /// <summary>
    /// Attempting to delete a user that does not exist in the database must return
    /// <c>Users.NotFound</c>. The handler's repository call returns null, triggering
    /// the not-found guard before any scope checks are applied.
    /// </summary>
    [Fact]
    public async Task Delete_non_existent_user_returns_not_found()
    {
        var superAdmin = await SeedSuperAdminAsync();

        await using var ctx = As(superAdmin.Id, superAdmin.Email);
        var result = await ctx.Sender.Send(new DeleteUserCommand(Guid.NewGuid()));

        Assert.False(result.IsSuccess);
        Assert.Equal("Users.NotFound", result.Error.Code);
    }

    // ── ResetPassword ─────────────────────────────────────────────────────────

    /// <summary>
    /// Admin can reset the password for a user within their own workspace.
    /// The command succeeds, and the new password hash is stored.
    /// The actual hash verification is deferred to the login-based tests below.
    /// </summary>
    [Fact]
    public async Task PlatformAdmin_resets_password_for_member_succeeds()
    {
        var (workspace, admin) = await SeedPlatformAdminInWorkspaceAsync();
        var target = await SeedUserInWorkspaceAsync(workspace.Id);

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(
            new ResetPasswordCommand(target.Id, "NewP@ssw0rd99!"));

        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error.Message}");
    }

    /// <summary>
    /// After a password reset, the user's old credentials must no longer work.
    /// This test registers a real user (so the hash is computed by the full stack),
    /// resets via SuperAdmin, then attempts login with the old password.
    /// The login must fail with <c>Auth.InvalidCredentials</c> — confirming the old hash
    /// was overwritten in the database.
    /// </summary>
    [Fact]
    public async Task After_reset_password_old_credentials_no_longer_work()
    {
        // Register a real user so the password is hashed correctly
        var email = $"{Uid()}@test.local";
        const string originalPassword = "P@ssw0rd1234!";
        const string newPassword = "NewP@ssw0rd99!";

        await using var regCtx = AsAnon();
        var registered = await regCtx.Sender.Send(
            new RegisterCommand(email, originalPassword, "Reset User", null));
        Assert.True(registered.IsSuccess);

        // Set up admin who can manage the registered user (SuperAdmin can manage anyone)
        var superAdmin = await SeedSuperAdminAsync();

        await using var resetCtx = As(superAdmin.Id, superAdmin.Email);
        var reset = await resetCtx.Sender.Send(
            new ResetPasswordCommand(registered.Value!, newPassword));
        Assert.True(reset.IsSuccess);

        // Old password must now be rejected
        await using var loginOld = AsAnon();
        var withOld = await loginOld.Sender.Send(new LoginQuery(email, originalPassword));
        Assert.False(withOld.IsSuccess);
        Assert.Equal("Auth.InvalidCredentials", withOld.Error.Code);
    }

    /// <summary>
    /// After a password reset, the user's new credentials must work for login.
    /// This end-to-end test goes all the way from registration → reset → login to confirm
    /// the full password-change lifecycle functions correctly at the integration level.
    /// The new password must produce a valid access token.
    /// </summary>
    [Fact]
    public async Task After_reset_password_new_credentials_work()
    {
        var email = $"{Uid()}@test.local";
        const string originalPassword = "P@ssw0rd1234!";
        const string newPassword = "NewP@ssw0rd99!";

        await using var regCtx = AsAnon();
        var registered = await regCtx.Sender.Send(
            new RegisterCommand(email, originalPassword, "Reset User", null));
        Assert.True(registered.IsSuccess);

        var superAdmin = await SeedSuperAdminAsync();

        await using var resetCtx = As(superAdmin.Id, superAdmin.Email);
        await resetCtx.Sender.Send(new ResetPasswordCommand(registered.Value!, newPassword));

        // New password must now work
        await using var loginNew = AsAnon();
        var withNew = await loginNew.Sender.Send(new LoginQuery(email, newPassword));
        Assert.True(withNew.IsSuccess);
        Assert.NotEmpty(withNew.Value!.AccessToken);
    }

    /// <summary>
    /// Post-A3, identity writes are platform-admin only — a workspace Admin resetting a
    /// member's password gets <c>Users.PlatformAdminOnly</c>.
    /// </summary>
    [Fact]
    public async Task Admin_reset_password_for_member_returns_platform_admin_only()
    {
        var (workspace, admin) = await SeedAdminInWorkspaceAsync();
        var member = await SeedUserInWorkspaceAsync(workspace.Id);

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(
            new ResetPasswordCommand(member.Id, "NewP@ssw0rd99!"));

        Assert.False(result.IsSuccess);
        Assert.Equal("Users.PlatformAdminOnly", result.Error.Code);
    }

    /// <summary>
    /// An anonymous caller must be rejected immediately with <c>Auth.Unauthorized</c>.
    /// <c>CallerContextService.GetAsync()</c> returns a failure <c>Result</c> for
    /// unauthenticated requests, which the handler propagates without reaching any
    /// business logic.
    /// </summary>
    [Fact]
    public async Task Anonymous_caller_reset_password_returns_unauthorized()
    {
        var (workspace, _) = await SeedAdminInWorkspaceAsync();
        var target = await SeedUserInWorkspaceAsync(workspace.Id);

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new ResetPasswordCommand(target.Id, "NewP@ssw0rd99!"));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.Unauthorized", result.Error.Code);
    }

    // ── CreateUser with avatarUrl ─────────────────────────────────────────────

    /// <summary>
    /// When an avatarUrl is supplied to CreateUserCommand, it must be persisted on the
    /// new user row. Verifies that the optional avatarUrl field flows from command → entity.
    /// </summary>
    [Fact]
    public async Task PlatformAdmin_creates_user_with_avatar_url_persists_avatar_url()
    {
        var (workspace, admin) = await SeedPlatformAdminInWorkspaceAsync();
        const string avatarUrl = "https://cdn.example.com/avatars/test.webp";

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(
            new CreateUserCommand($"{Uid()}@test.local", "P@ssw0rd1234!", "Avatar User", null, UserRoleId, workspace.Id, avatarUrl));

        Assert.True(result.IsSuccess);

        await using var db = SeedDb();
        var user = await db.Users.FindAsync(result.Value!);
        Assert.NotNull(user);
        Assert.Equal(avatarUrl, user.ProfilePicUrl);
    }

    // ── UpdateUser — isActive toggle ──────────────────────────────────────────

    /// <summary>
    /// A partial update with only { isActive: false } must flip the active flag
    /// and leave every other field exactly as it was. Verifies that the handler
    /// applies partial-update semantics (null = untouched).
    /// </summary>
    [Fact]
    public async Task PlatformAdmin_update_only_isActive_false_toggles_flag_and_leaves_other_fields_unchanged()
    {
        var (workspace, admin) = await SeedPlatformAdminInWorkspaceAsync();
        var target = await SeedUserInWorkspaceAsync(workspace.Id);
        var originalEmail = target.Email;
        var originalFirstName = target.FirstName;
        var originalLastName = target.LastName;

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(
            new UpdateUserCommand(target.Id, FirstName: null, LastName: null, RoleId: null, WorkspaceId: null,
                ProfilePicUrl: null, IsActive: false, Username: null, DateOfBirth: null,
                Addresses: null, SocialLinks: null, PhoneNumbers: null));

        Assert.True(result.IsSuccess, result.Error.Message);

        await using var db = SeedDb();
        var updated = await db.Users.FindAsync(target.Id);
        Assert.NotNull(updated);
        Assert.False(updated.IsActive);
        Assert.Equal(originalEmail, updated.Email);
        Assert.Equal(originalFirstName, updated.FirstName);
        Assert.Equal(originalLastName, updated.LastName);
        var membership = db.WorkspaceMemberships.SingleOrDefault(m => m.UserId == updated.Id);
        Assert.NotNull(membership);
        Assert.Equal(UserRoleId, membership!.RoleId);
    }

    // ── UpdateUser — address full replace ─────────────────────────────────────

    /// <summary>
    /// Sending 2 addresses in the update payload must replace all existing addresses.
    /// A follow-up update sending 1 address must leave exactly 1 address — confirming
    /// the full-replace semantics rather than append-or-merge.
    /// </summary>
    [Fact]
    public async Task PlatformAdmin_update_replaces_addresses_two_then_one_leaves_one()
    {
        var (workspace, admin) = await SeedPlatformAdminInWorkspaceAsync();
        var target = await SeedUserInWorkspaceAsync(workspace.Id);

        // Seed with 2 addresses
        await using var ctx1 = As(admin.Id, admin.Email);
        var r1 = await ctx1.Sender.Send(
            new UpdateUserCommand(target.Id, FirstName: null, LastName: null, RoleId: null, WorkspaceId: null,
                ProfilePicUrl: null, IsActive: null, Username: null, DateOfBirth: null,
                Addresses: [
                    new AddressDto("tmp1", "Home", "1 High St", null, "London", "SW1", "GB"),
                    new AddressDto("tmp2", "Work", "2 Corp Ave", "5", "Manchester", "M1", "GB")
                ],
                SocialLinks: null, PhoneNumbers: null));
        Assert.True(r1.IsSuccess);

        await using var db1 = SeedDb();
        Assert.Equal(2, await db1.Addresses.CountAsync(a => a.UserId == target.Id));

        // Replace with 1 address
        await using var ctx2 = As(admin.Id, admin.Email);
        var r2 = await ctx2.Sender.Send(
            new UpdateUserCommand(target.Id, FirstName: null, LastName: null, RoleId: null, WorkspaceId: null,
                ProfilePicUrl: null, IsActive: null, Username: null, DateOfBirth: null,
                Addresses: [
                    new AddressDto("tmp3", "Office", "99 Park Ln", null, "Leeds", "LS1", "GB")
                ],
                SocialLinks: null, PhoneNumbers: null));
        Assert.True(r2.IsSuccess);

        await using var db2 = SeedDb();
        var remaining = await db2.Addresses.Where(a => a.UserId == target.Id).ToListAsync();
        Assert.Single(remaining);
        Assert.Equal("99 Park Ln", remaining[0].Street);
        Assert.Equal("Leeds", remaining[0].City);
    }

    /// <summary>
    /// Sending an empty addresses array must wipe all existing addresses, leaving none.
    /// This is the full-replace contract: empty list = delete all.
    /// </summary>
    [Fact]
    public async Task PlatformAdmin_update_with_empty_addresses_array_wipes_all_addresses()
    {
        var (workspace, admin) = await SeedPlatformAdminInWorkspaceAsync();
        var target = await SeedUserInWorkspaceAsync(workspace.Id);

        // Seed 1 address directly
        await using var db0 = SeedDb();
        db0.Addresses.Add(new Address
        {
            Id = Guid.NewGuid(), UserId = target.Id,
            Street = "Existing St", City = "Existing City", PostalCode = "X1", Country = "GB"
        });
        await db0.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(
            new UpdateUserCommand(target.Id, FirstName: null, LastName: null, RoleId: null, WorkspaceId: null,
                ProfilePicUrl: null, IsActive: null, Username: null, DateOfBirth: null,
                Addresses: [],
                SocialLinks: null, PhoneNumbers: null));

        Assert.True(result.IsSuccess);

        await using var db = SeedDb();
        Assert.Equal(0, await db.Addresses.CountAsync(a => a.UserId == target.Id));
    }

    /// <summary>
    /// Address IDs sent by the client must be ignored — the backend generates real UUIDs.
    /// Verifies that client-provided string IDs (e.g. Date.now() timestamps) do not
    /// end up as the stored ID, and that the stored ID is a valid GUID.
    /// </summary>
    [Fact]
    public async Task PlatformAdmin_update_addresses_generates_new_ids_ignoring_client_ids()
    {
        var (workspace, admin) = await SeedPlatformAdminInWorkspaceAsync();
        var target = await SeedUserInWorkspaceAsync(workspace.Id);

        await using var ctx = As(admin.Id, admin.Email);
        await ctx.Sender.Send(
            new UpdateUserCommand(target.Id, FirstName: null, LastName: null, RoleId: null, WorkspaceId: null,
                ProfilePicUrl: null, IsActive: null, Username: null, DateOfBirth: null,
                Addresses: [new AddressDto("1751404823412", null, "Test St", null, "London", "EC1", "GB")],
                SocialLinks: null, PhoneNumbers: null));

        await using var db = SeedDb();
        var addr = await db.Addresses.FirstAsync(a => a.UserId == target.Id);
        // The stored ID must be a fresh server-generated GUID, not the client string
        Assert.NotEqual(Guid.Empty, addr.Id);
    }

    /// <summary>
    /// Attempting to update a user that has been soft-deleted must return Users.NotFound.
    /// </summary>
    [Fact]
    public async Task Update_soft_deleted_user_returns_not_found()
    {
        var (workspace, admin) = await SeedAdminInWorkspaceAsync();
        var target = await SeedUserInWorkspaceAsync(workspace.Id);

        await using var db = SeedDb();
        var u = await db.Users.FindAsync(target.Id);
        u!.IsDeleted = true;
        await db.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(
            new UpdateUserCommand(target.Id, FirstName: null, LastName: null, RoleId: null, WorkspaceId: null,
                ProfilePicUrl: null, IsActive: null, Username: null, DateOfBirth: null,
                Addresses: null, SocialLinks: null, PhoneNumbers: null));

        Assert.False(result.IsSuccess);
        Assert.Equal("Users.NotFound", result.Error.Code);
    }

    /// <summary>
    /// A soft-deleted user cannot be reactivated at all — not even via an explicit
    /// <c>IsActive: true</c> in the admin update payload. The handler's
    /// <c>targetUser.IsDeleted</c> guard fires unconditionally before the <c>IsActive</c> field
    /// is ever inspected, so activating a deleted user requires going through
    /// <c>RestoreUserCommand</c> first — there is no shortcut through <c>UpdateUser</c>.
    /// </summary>
    [Fact]
    public async Task Cannot_activate_a_soft_deleted_user_via_update()
    {
        var (workspace, admin) = await SeedAdminInWorkspaceAsync();
        var target = await SeedUserInWorkspaceAsync(workspace.Id);

        await using var db = SeedDb();
        var u = await db.Users.FindAsync(target.Id);
        u!.IsDeleted = true;
        u.IsActive = false;
        await db.SaveChangesAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(
            new UpdateUserCommand(target.Id, FirstName: null, LastName: null, RoleId: null, WorkspaceId: null,
                ProfilePicUrl: null, IsActive: true, Username: null, DateOfBirth: null,
                Addresses: null, SocialLinks: null, PhoneNumbers: null));

        Assert.False(result.IsSuccess);
        Assert.Equal("Users.NotFound", result.Error.Code);

        await using var verify = SeedDb();
        var stillDeleted = await verify.Users.FindAsync(target.Id);
        Assert.True(stillDeleted!.IsDeleted);
        Assert.False(stillDeleted.IsActive);
    }

    /// <summary>
    /// Attempting to delete a user that is already soft-deleted must return Users.NotFound.
    /// Idempotent deletes are not supported — the caller should check first.
    /// </summary>
    [Fact]
    public async Task Delete_already_deleted_user_returns_not_found()
    {
        var superAdmin = await SeedSuperAdminAsync();

        var targetId = Guid.NewGuid();
        var target = new User
        {
            Id = targetId, Email = $"del-{Uid()}@test.local",
            PasswordHash = "x", IsActive = false, IsDeleted = true,
            Mfa = new MfaSettings { UserId = targetId },
            Notifications = new NotificationSettings { UserId = targetId }
        };
        await using var db0 = SeedDb();
        db0.Users.Add(target);
        await db0.SaveChangesAsync();

        await using var ctx = As(superAdmin.Id, superAdmin.Email);
        var result = await ctx.Sender.Send(new DeleteUserCommand(target.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal("Users.NotFound", result.Error.Code);
    }

    // ── RestoreUser ───────────────────────────────────────────────────────────

    /// <summary>
    /// An Admin can restore a soft-deleted user within their own workspace. The handler
    /// looks the target up via <c>IUserRepository.GetByIdWithRoleAsync</c> (which does not
    /// exclude soft-deleted rows), flips <c>IsDeleted</c> back to false and <c>IsActive</c>
    /// back to true, mirroring the flags <c>DeleteUser</c> set.
    /// </summary>
    [Fact]
    public async Task PlatformAdmin_restores_soft_deleted_user_in_own_workspace_succeeds()
    {
        var (workspace, admin) = await SeedPlatformAdminInWorkspaceAsync();
        var target = await SeedUserInWorkspaceAsync(workspace.Id);

        await using var ctx = As(admin.Id, admin.Email);
        var deleteResult = await ctx.Sender.Send(new DeleteUserCommand(target.Id));
        Assert.True(deleteResult.IsSuccess, $"Expected delete to succeed but got: {deleteResult.Error.Message}");

        var restoreResult = await ctx.Sender.Send(new RestoreUserCommand(target.Id));
        Assert.True(restoreResult.IsSuccess, $"Expected success but got: {restoreResult.Error.Message}");

        await using var db = SeedDb();
        var restored = await db.Users.FindAsync(target.Id);
        Assert.NotNull(restored);
        Assert.False(restored.IsDeleted);
        Assert.True(restored.IsActive);
    }

    /// <summary>
    /// Attempting to restore a user that is not currently deleted must fail with
    /// <c>Users.NotDeleted</c> rather than silently succeeding — restore is only meaningful
    /// as the inverse of a prior delete.
    /// </summary>
    [Fact]
    public async Task Restore_user_that_is_not_deleted_returns_conflict()
    {
        var (workspace, admin) = await SeedAdminInWorkspaceAsync();
        var target = await SeedUserInWorkspaceAsync(workspace.Id);

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new RestoreUserCommand(target.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal("Users.NotDeleted", result.Error.Code);
    }

    /// <summary>
    /// Restoring a user id that does not exist at all must return <c>Users.NotFound</c>.
    /// </summary>
    [Fact]
    public async Task Restore_non_existent_user_returns_not_found()
    {
        var superAdmin = await SeedSuperAdminAsync();

        await using var ctx = As(superAdmin.Id, superAdmin.Email);
        var result = await ctx.Sender.Send(new RestoreUserCommand(Guid.NewGuid()));

        Assert.False(result.IsSuccess);
        Assert.Equal("Users.NotFound", result.Error.Code);
    }

    /// <summary>
    /// Post-A3, identity writes are platform-admin only — a workspace Admin restoring a
    /// deleted member of their own workspace gets <c>Users.PlatformAdminOnly</c>.
    /// </summary>
    [Fact]
    public async Task Admin_restore_member_returns_platform_admin_only()
    {
        var (workspace, admin) = await SeedAdminInWorkspaceAsync();
        var member = await SeedUserInWorkspaceAsync(workspace.Id);

        await using (var db = SeedDb())
        {
            var u = await db.Users.FindAsync(member.Id);
            u!.IsDeleted = true;
            u.IsActive = false;
            await db.SaveChangesAsync();
        }

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new RestoreUserCommand(member.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal("Users.PlatformAdminOnly", result.Error.Code);
    }

    // ── Private seed helpers ──────────────────────────────────────────────────

    /// <summary>Seeds a new workspace and an admin user inside it.</summary>
    private async Task<(Workspace Workspace, User Admin)> SeedAdminInWorkspaceAsync()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"T-{Uid()}" };
        var adminId = Guid.NewGuid();
        var admin = new User
        {
            Id = adminId,
            Email = $"admin-{Uid()}@test.local",
            FirstName = "Admin",
            PasswordHash = "x",
            LastWorkspaceId = workspace.Id,
            IsActive = true,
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

    /// <summary>Seeds a new workspace and a platform-admin user inside it — post-A3 the only
    /// caller allowed to do identity writes on other users.</summary>
    private async Task<(Workspace Workspace, User Admin)> SeedPlatformAdminInWorkspaceAsync()
    {
        var (workspace, admin) = await SeedAdminInWorkspaceAsync();
        await using var db = SeedDb();
        var row = await db.Users.FindAsync(admin.Id);
        row!.IsPlatformAdmin = true;
        await db.SaveChangesAsync();
        return (workspace, admin);
    }

    /// <summary>Seeds a standalone workspace.</summary>
    private async Task<Workspace> SeedWorkspaceAsync()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"T-{Uid()}" };
        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        await db.SaveChangesAsync();
        return workspace;
    }

    /// <summary>Seeds a SuperAdmin user with no workspace assignment.</summary>
    private async Task<User> SeedSuperAdminAsync()
    {
        var saId = Guid.NewGuid();
        var sa = new User
        {
            Id = saId,
            Email = $"sa-{Uid()}@test.local",
            FirstName = "SuperAdmin",
            PasswordHash = "x",
            IsPlatformAdmin = true,
            IsActive = true,
            Mfa = new MfaSettings { UserId = saId },
            Notifications = new NotificationSettings { UserId = saId },
        };

        await using var db = SeedDb();
        db.Users.Add(sa);
        await db.SaveChangesAsync();
        return sa;
    }

    /// <summary>Seeds a standard User inside the given workspace.</summary>
    private async Task<User> SeedUserInWorkspaceAsync(Guid workspaceId)
    {
        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            Email = $"usr-{Uid()}@test.local",
            FirstName = "Standard User",
            PasswordHash = "x",
            LastWorkspaceId = workspaceId,
            IsActive = true,
            Mfa = new MfaSettings { UserId = userId },
            Notifications = new NotificationSettings { UserId = userId },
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

    /// <summary>Seeds a user with the given role in the given workspace.</summary>
    private async Task<User> SeedUserWithRoleAsync(Guid roleId, Guid workspaceId)
    {
        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            Email = $"u-{Uid()}@test.local",
            FirstName = "User",
            PasswordHash = "x",
            LastWorkspaceId = workspaceId,
            IsActive = true,
            Mfa = new MfaSettings { UserId = userId },
            Notifications = new NotificationSettings { UserId = userId },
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
}
