using System.Linq;
using Microsoft.EntityFrameworkCore;
using Core.Application.Common;
using Core.Application.Features.Auth.Commands.Register;
using Core.Application.Features.Auth.Queries.Login;
using Core.Application.Features.Users.Commands.CreateUser;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Integration tests for the authentication flows: registration and login.
///
/// All tests run against a real PostgreSQL container.  Registration and login
/// commands / queries are public (no authenticated caller), so every context
/// is constructed with <see cref="IntegrationTestBase.AsAnon"/>.
/// </summary>
[Collection("Integration")]
public sealed class AuthTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    // ── Register ──────────────────────────────────────────────────────────────

    /// <summary>
    /// A complete, valid <c>RegisterCommand</c> (unique email + compliant password + name)
    /// must succeed and return a non-empty Guid for the newly created user.
    /// This is the baseline happy path for self-service registration.
    /// </summary>
    [Fact]
    public async Task Register_valid_data_returns_new_user_id()
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(
            new RegisterCommand($"{Uid()}@test.local", "P@ssw0rd1234!", "Test User", null));

        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error.Message}");
        Assert.NotEqual(Guid.Empty, result.Value);
    }

    /// <summary>
    /// Phase 19 (Plan.md): every registration auto-creates a "Personal" workspace, and the
    /// registering user is its sole member with the Admin role — never the plain User role,
    /// and never zero workspaces. The <c>WorkspaceMembership</c> row is the only record of
    /// that (the <c>User.RoleId</c>/<c>User.WorkspaceId</c> mirrors were dropped in batch A5)
    /// and backs the workspace-switching endpoints.
    /// </summary>
    [Fact]
    public async Task Register_creates_personal_workspace_with_admin_membership()
    {
        var email = $"{Uid()}@test.local";

        await using var regCtx = AsAnon();
        var result = await regCtx.Sender.Send(new RegisterCommand(email, "P@ssw0rd1234!", "User", null));

        Assert.True(result.IsSuccess);

        await using var db = SeedDb();
        var user = await db.Users.FindAsync(result.Value!);
        Assert.NotNull(user);
        Assert.NotNull(user!.LastWorkspaceId);

        var membership = db.WorkspaceMemberships.SingleOrDefault(m => m.UserId == user.Id);
        Assert.NotNull(membership);
        Assert.Equal(user.LastWorkspaceId, membership!.WorkspaceId);
        Assert.Equal(AdminRoleId, membership.RoleId);
        Assert.True(membership.IsActive);
    }

    /// <summary>
    /// Registering with an email that is already in use must fail with the
    /// <c>Auth.EmailAlreadyExists</c> conflict error. The second registration is rejected
    /// before any new user record is written, preserving email uniqueness.
    /// </summary>
    [Fact]
    public async Task Register_duplicate_email_returns_conflict()
    {
        var email = $"{Uid()}@test.local";

        await using var ctx1 = AsAnon();
        var first = await ctx1.Sender.Send(new RegisterCommand(email, "P@ssw0rd1234!", "First", null));
        Assert.True(first.IsSuccess);

        await using var ctx2 = AsAnon();
        var second = await ctx2.Sender.Send(new RegisterCommand(email, "P@ssw0rd1234!", "Second", null));

        Assert.False(second.IsSuccess);
        Assert.Equal("Auth.EmailAlreadyExists", second.Error.Code);
    }

    /// <summary>
    /// A SuperAdmin creating a user via <c>CreateUserCommand</c> with an explicit <c>WorkspaceId</c>
    /// must result in the new user being associated with that workspace. SuperAdmin is not scoped
    /// to any workspace, so the target workspace can be any existing workspace.
    /// </summary>
    [Fact]
    public async Task CreateUser_with_explicit_workspace_creates_user_in_that_workspace()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"T-{Uid()}" };
        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        await db.SaveChangesAsync();

        var superAdmin = await SeedSuperAdminAsync();
        await using var ctx = As(superAdmin.Id, superAdmin.Email);
        var result = await ctx.Sender.Send(
            new CreateUserCommand($"{Uid()}@test.local", "P@ssw0rd1234!", "Workspaceed", null, UserRoleId, workspace.Id));

        Assert.True(result.IsSuccess);

        await using var verifyDb = SeedDb();
        var user = await verifyDb.Users.FindAsync(result.Value!);
        Assert.NotNull(user);
        Assert.Equal(workspace.Id, user.LastWorkspaceId);
    }

    /// <summary>
    /// A SuperAdmin creating a user via <c>CreateUserCommand</c> with an explicit <c>RoleId</c>
    /// must result in the new user being assigned that role. Public registration always assigns
    /// the default User role; privileged role assignment belongs exclusively to this admin path.
    /// </summary>
    [Fact]
    public async Task CreateUser_with_explicit_role_uses_that_role()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"T-{Uid()}" };
        await using var db0 = SeedDb();
        db0.Workspaces.Add(workspace);
        await db0.SaveChangesAsync();

        var superAdmin = await SeedSuperAdminAsync();
        await using var ctx = As(superAdmin.Id, superAdmin.Email);
        var result = await ctx.Sender.Send(
            new CreateUserCommand($"{Uid()}@test.local", "P@ssw0rd1234!", "Admin", null, AdminRoleId, workspace.Id));

        Assert.True(result.IsSuccess);

        await using var db = SeedDb();
        var user = await db.Users.FindAsync(result.Value!);
        Assert.NotNull(user);
        var membership = db.WorkspaceMemberships.SingleOrDefault(m => m.UserId == user.Id);
        Assert.NotNull(membership);
        Assert.Equal(workspace.Id, membership!.WorkspaceId);
        Assert.Equal(AdminRoleId, membership.RoleId);
    }

    // ── Login ─────────────────────────────────────────────────────────────────

    /// <summary>
    /// A registered user logging in with correct credentials must receive both a
    /// signed access token and a refresh token. This is the core token-issuance happy path.
    /// Both tokens must be non-empty strings; structure is verified in a separate test.
    /// </summary>
    [Fact]
    public async Task Login_valid_credentials_returns_access_and_refresh_tokens()
    {
        var email = $"{Uid()}@test.local";
        const string password = "P@ssw0rd1234!";

        // Register first so the password hash is stored correctly
        await using var regCtx = AsAnon();
        await regCtx.Sender.Send(new RegisterCommand(email, password, "Login User", null));

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new LoginQuery(email, password));

        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error.Message}");
        Assert.NotEmpty(result.Value!.AccessToken);
        Assert.NotEmpty(result.Value.RefreshToken);
    }

    /// <summary>
    /// The access token returned by login must be a structurally valid JWT, which
    /// always has exactly three dot-separated base64url segments (header, payload, signature).
    /// This confirms the token format without requiring the full JWT validation stack
    /// or the signing key to be imported in the test.
    /// </summary>
    [Fact]
    public async Task Login_access_token_is_a_valid_jwt_with_three_parts()
    {
        var email = $"{Uid()}@test.local";
        const string password = "P@ssw0rd1234!";

        await using var regCtx = AsAnon();
        await regCtx.Sender.Send(new RegisterCommand(email, password, "JWT User", null));

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new LoginQuery(email, password));

        Assert.True(result.IsSuccess);
        // A valid JWT always has exactly 3 base64url parts separated by '.'
        var parts = result.Value!.AccessToken.Split('.');
        Assert.Equal(3, parts.Length);
    }

    /// <summary>
    /// Submitting the correct email with an incorrect password must be rejected with
    /// <c>Auth.InvalidCredentials</c>. The same error code is used whether the email
    /// exists or not, preventing email enumeration attacks.
    /// </summary>
    [Fact]
    public async Task Login_wrong_password_returns_unauthorized()
    {
        var email = $"{Uid()}@test.local";

        await using var regCtx = AsAnon();
        await regCtx.Sender.Send(new RegisterCommand(email, "P@ssw0rd1234!", "User", null));

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new LoginQuery(email, "WrongPassword!99"));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.InvalidCredentials", result.Error.Code);
    }

    /// <summary>
    /// Logging in with an email address that has never been registered must return
    /// <c>Auth.InvalidCredentials</c> — the same code as a wrong-password attempt.
    /// This prevents callers from discovering which email addresses are registered.
    /// </summary>
    [Fact]
    public async Task Login_non_existent_email_returns_unauthorized()
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(
            new LoginQuery($"ghost-{Uid()}@test.local", "AnyP@ssw0rd1234!"));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.InvalidCredentials", result.Error.Code);
    }

    /// <summary>
    /// A user that has been soft-deleted (<c>IsDeleted = true</c>) must not be able to log in,
    /// even if their record still exists in the database. The login handler treats deleted users
    /// the same as non-existent users — returning <c>Auth.InvalidCredentials</c> — so that
    /// decommissioned accounts cannot be re-accessed.
    /// </summary>
    [Fact]
    public async Task Login_deleted_user_returns_unauthorized()
    {
        // Seed a user that is soft-deleted
        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            Email = $"del-{Uid()}@test.local",
            PasswordHash = "x",
            IsActive = false,
            IsDeleted = true,
            Mfa = new MfaSettings { UserId = userId },
            Notifications = new NotificationSettings { UserId = userId }
        };

        await using var db = SeedDb();
        db.Users.Add(user);
        await db.SaveChangesAsync();

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new LoginQuery(user.Email, "AnyPassword"));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.InvalidCredentials", result.Error.Code);
    }

    /// <summary>
    /// A deactivated account (<c>IsActive = false</c>, not deleted) that submits a WRONG
    /// password must get the same generic <c>Auth.InvalidCredentials</c> as a missing
    /// user — the deactivation message is only revealed to someone who proved the
    /// password, so account status stays hidden from everyone else.
    /// </summary>
    [Fact]
    public async Task Login_inactive_user_wrong_password_returns_invalid_credentials()
    {
        var (email, _) = await RegisterAndDeactivateAsync(mfaEnabled: false);

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new LoginQuery(email, "WrongPassword!99"));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.InvalidCredentials", result.Error.Code);
        Assert.Equal(ErrorType.Unauthorized, result.Error.Type);
    }

    /// <summary>
    /// A deactivated account that submits the CORRECT password must be told why it
    /// cannot sign in: 403 <c>Auth.AccountDeactivated</c> — no access/refresh tokens,
    /// no MFA challenge (even with a channel enabled), and no refresh-token row.
    /// Revealing deactivation only after password proof keeps account existence
    /// hidden from anyone who does not know the password.
    /// </summary>
    [Fact]
    public async Task Login_inactive_user_correct_password_returns_account_deactivated()
    {
        var (email, userId) = await RegisterAndDeactivateAsync(mfaEnabled: true);

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new LoginQuery(email, "P@ssw0rd1234!"));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.AccountDeactivated", result.Error.Code);
        Assert.Equal(ErrorType.Forbidden, result.Error.Type);
        Assert.Null(result.Value);

        await using var db = SeedDb();
        Assert.False(await db.RefreshTokens.AnyAsync(r => r.UserId == userId));
    }

    /// <summary>
    /// A soft-deleted account must stay generic even with the CORRECT password —
    /// deletion is not a "deactivated" state and must not be distinguishable either.
    /// </summary>
    [Fact]
    public async Task Login_deleted_user_correct_password_returns_invalid_credentials()
    {
        var email = $"{Uid()}@test.local";
        const string password = "P@ssw0rd1234!";

        await using var regCtx = AsAnon();
        await regCtx.Sender.Send(new RegisterCommand(email, password, "Deleted User", null));

        await using var db = SeedDb();
        var user = await db.Users.Include(u => u.Mfa).FirstAsync(u => u.Email == email);
        user.IsDeleted = true;
        user.IsActive = false;
        await db.SaveChangesAsync();

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new LoginQuery(email, password));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.InvalidCredentials", result.Error.Code);
        Assert.Equal(ErrorType.Unauthorized, result.Error.Type);
    }

    /// <summary>
    /// Each successful login call must generate a fresh, cryptographically random refresh token.
    /// Calling login twice with the same credentials must produce two different refresh token
    /// values — confirming the randomness and that previous tokens are not reused.
    /// This supports concurrent sessions from different devices.
    /// </summary>
    [Fact]
    public async Task Login_produces_different_refresh_tokens_on_each_call()
    {
        var email = $"{Uid()}@test.local";
        const string password = "P@ssw0rd1234!";

        await using var regCtx = AsAnon();
        await regCtx.Sender.Send(new RegisterCommand(email, password, "Multi-Login User", null));

        string token1, token2;

        await using var ctx1 = AsAnon();
        var r1 = await ctx1.Sender.Send(new LoginQuery(email, password));
        Assert.True(r1.IsSuccess);
        token1 = r1.Value!.RefreshToken;

        await using var ctx2 = AsAnon();
        var r2 = await ctx2.Sender.Send(new LoginQuery(email, password));
        Assert.True(r2.IsSuccess);
        token2 = r2.Value!.RefreshToken;

        // Each login issues a fresh cryptographically-random token
        Assert.NotEqual(token1, token2);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    /// <summary>Registers a real user (real password hash + workspace membership),
    /// then flips <c>IsActive</c> off — optionally arming TOTP so a wrong-order
    /// implementation would issue an MFA challenge instead of the 403.</summary>
    private async Task<(string Email, Guid UserId)> RegisterAndDeactivateAsync(bool mfaEnabled)
    {
        var email = $"{Uid()}@test.local";
        const string password = "P@ssw0rd1234!";

        await using var regCtx = AsAnon();
        await regCtx.Sender.Send(new RegisterCommand(email, password, "Deactivated User", null));

        await using var db = SeedDb();
        var user = await db.Users.Include(u => u.Mfa).FirstAsync(u => u.Email == email);
        user.IsActive = false;
        if (mfaEnabled) user.Mfa.IsTotpMfaEnabled = true;
        await db.SaveChangesAsync();
        return (email, user.Id);
    }

    private async Task<User> SeedSuperAdminAsync()
    {
        var superAdminId = Guid.NewGuid();
        var sa = new User
        {
            Id = superAdminId,
            Email = $"sa-{Uid()}@test.local",
            FirstName = "SuperAdmin",
            PasswordHash = "x",
            IsPlatformAdmin = true,
            IsActive = true,
            Mfa = new MfaSettings { UserId = superAdminId },
            Notifications = new NotificationSettings { UserId = superAdminId },
        };

        await using var db = SeedDb();
        db.Users.Add(sa);
        await db.SaveChangesAsync();
        return sa;
    }
}
