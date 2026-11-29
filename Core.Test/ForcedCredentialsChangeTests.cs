using System.Security.Cryptography;
using System.Text;
using Core.Application.Features.Account.Commands.ChangeInitialCredentials;
using Core.Application.Features.Account.Commands.UpdateMySecurity;
using Core.Application.Features.Account.Queries.GetMyProfile;
using Core.Application.Features.Auth.Commands.Logout;
using Core.Application.Features.Auth.Commands.Refresh;
using Core.Application.Features.Auth.Queries.Login;
using Core.Application.Features.Profile.Commands.ChangeEmail;
using Core.Application.Features.Profile.Commands.ChangePassword;
using Core.Domain.Identity;
using Core.Infrastructure.Identity;
using Core.Infrastructure.Persistence;
using Core.Test.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Core.Test;

/// <summary>
/// Integration tests for the forced credentials rotation (<c>User.MustChangeCredentials</c>):
/// the pipeline block, the single <c>ChangeInitialCredentials</c> command that is the only
/// way to clear it, and the seeder flag on the well-known development admin.
/// </summary>
[Collection("Integration")]
public sealed class ForcedCredentialsChangeTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private const string CurrentPassword = "P@ssw0rd1234!";
    private const string NewPassword = "N3wP@ssw0rd!";

    // ── Enforcement behaviour ─────────────────────────────────────────────

    /// <summary>
    /// While flagged, every request that is not on the allow-list must be rejected with
    /// 403 <c>Auth.CredentialsChangeRequired</c> — queries and commands alike.
    /// </summary>
    [Fact]
    public async Task Flagged_user_normal_query_and_commands_return_forbidden()
    {
        var user = await SeedUserAsync(mustChangeCredentials: true);

        await using var ctx = As(user.Id, user.Email);

        var query = await ctx.Sender.Send(new GetMyProfileQuery());
        Assert.False(query.IsSuccess);
        Assert.Equal("Auth.CredentialsChangeRequired", query.Error.Code);

        var changePassword = await ctx.Sender.Send(
            new ChangePasswordCommand(CurrentPassword, NewPassword));
        Assert.False(changePassword.IsSuccess);
        Assert.Equal("Auth.CredentialsChangeRequired", changePassword.Error.Code);

        var updateSecurity = await ctx.Sender.Send(new UpdateMySecurityCommand(
            CurrentPassword, NewPassword, NewPassword));
        Assert.False(updateSecurity.IsSuccess);
        Assert.Equal("Auth.CredentialsChangeRequired", updateSecurity.Error.Code);

        var changeEmail = await ctx.Sender.Send(
            new ChangeEmailCommand($"other-{Uid()}@test.local", CurrentPassword));
        Assert.False(changeEmail.IsSuccess);
        Assert.Equal("Auth.CredentialsChangeRequired", changeEmail.Error.Code);
    }

    /// <summary>
    /// Refresh and logout are on the allow-list — a flagged session must be able to rotate
    /// its access token and to sign out. The refresh response also reports the flag.
    /// </summary>
    [Fact]
    public async Task Flagged_user_refresh_and_logout_still_work()
    {
        var (user, plainToken) = await SeedFlaggedUserWithRefreshTokenAsync();
        var logoutToken = $"tok-{Uid()}";

        await using (var db = SeedDb())
        {
            db.RefreshTokens.Add(new RefreshToken
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                SessionId = Guid.NewGuid(),
                TokenHash = Sha256(logoutToken),
                ExpiresAt = DateTimeOffset.UtcNow.AddDays(30),
                CreatedAt = DateTimeOffset.UtcNow,
                CreatedBy = "system"
            });
            await db.SaveChangesAsync();
        }

        await using var refreshCtx = AsAnon();
        var refresh = await refreshCtx.Sender.Send(new RefreshCommand(plainToken));
        Assert.True(refresh.IsSuccess, $"Expected refresh to succeed but got: {refresh.Error.Message}");
        Assert.True(refresh.Value!.MustChangeCredentials);

        await using var logoutCtx = AsAnon();
        var logout = await logoutCtx.Sender.Send(new LogoutCommand(logoutToken));
        Assert.True(logout.IsSuccess, $"Expected logout to succeed but got: {logout.Error.Message}");
    }

    // ── ChangeInitialCredentials ────────────────────────────────────────────

    /// <summary>
    /// Re-submitting the current email (even with different casing) is a field-level
    /// validation error — the account must leave the seeded address behind.
    /// </summary>
    [Fact]
    public async Task InitialCredentials_unchanged_email_returns_validation_error()
    {
        var user = await SeedUserAsync(mustChangeCredentials: true);

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new ChangeInitialCredentialsCommand(
            NewEmail: user.Email.ToUpperInvariant(),
            NewUsername: $"user-{Uid()}",
            CurrentPassword: CurrentPassword,
            NewPassword: NewPassword));

        Assert.False(result.IsSuccess);
        Assert.Equal("Validation.Failed", result.Error.Code);
        Assert.Contains("Auth.EmailUnchanged", result.Error.FieldErrors!["NewEmail"]);
        Assert.True(await FlagStillSetAsync(user.Id));
    }

    /// <summary>
    /// Re-submitting the current password as the "new" password is a field-level
    /// validation error — the point of the rotation is changing it.
    /// </summary>
    [Fact]
    public async Task InitialCredentials_unchanged_password_returns_validation_error()
    {
        var user = await SeedUserAsync(mustChangeCredentials: true);

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new ChangeInitialCredentialsCommand(
            NewEmail: $"rotated-{Uid()}@test.local",
            NewUsername: $"user-{Uid()}",
            CurrentPassword: CurrentPassword,
            NewPassword: CurrentPassword));

        Assert.False(result.IsSuccess);
        Assert.Equal("Validation.Failed", result.Error.Code);
        Assert.Contains("Auth.PasswordUnchanged", result.Error.FieldErrors!["NewPassword"]);
        Assert.True(await FlagStillSetAsync(user.Id));
    }

    /// <summary>
    /// The rotation covers the username too: re-submitting the one the account already
    /// carries (even with different casing) is a field-level validation error. The seeded
    /// admin's username starts out null, so any value counts as a change for it.
    /// </summary>
    [Fact]
    public async Task InitialCredentials_unchanged_username_returns_validation_error()
    {
        var user = await SeedUserAsync(mustChangeCredentials: true, username: "kept-name");

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new ChangeInitialCredentialsCommand(
            NewEmail: $"rotated-{Uid()}@test.local",
            NewUsername: "KEPT-NAME",
            CurrentPassword: CurrentPassword,
            NewPassword: NewPassword));

        Assert.False(result.IsSuccess);
        Assert.Equal("Validation.Failed", result.Error.Code);
        Assert.Contains("Auth.UsernameUnchanged", result.Error.FieldErrors!["NewUsername"]);
        Assert.True(await FlagStillSetAsync(user.Id));
    }

    [Fact]
    public async Task InitialCredentials_wrong_current_password_returns_unauthorized()
    {
        var user = await SeedUserAsync(mustChangeCredentials: true);

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new ChangeInitialCredentialsCommand(
            NewEmail: $"rotated-{Uid()}@test.local",
            NewUsername: $"user-{Uid()}",
            CurrentPassword: "WrongP@ssw0rd!",
            NewPassword: NewPassword));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.InvalidCredentials", result.Error.Code);
        Assert.True(await FlagStillSetAsync(user.Id));
    }

    [Fact]
    public async Task InitialCredentials_email_of_another_user_returns_conflict()
    {
        var other = await SeedUserAsync(mustChangeCredentials: false);
        var user = await SeedUserAsync(mustChangeCredentials: true);

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new ChangeInitialCredentialsCommand(
            NewEmail: other.Email,
            NewUsername: $"user-{Uid()}",
            CurrentPassword: CurrentPassword,
            NewPassword: NewPassword));

        Assert.False(result.IsSuccess);
        Assert.Equal("User.EmailTaken", result.Error.Code);
        Assert.True(await FlagStillSetAsync(user.Id));
    }

    /// <summary>
    /// The endpoint is only for flagged accounts — an unflagged caller gets
    /// <c>Auth.CredentialsChangeNotRequired</c> instead of a silent re-run.
    /// </summary>
    [Fact]
    public async Task InitialCredentials_unflagged_caller_returns_conflict()
    {
        var user = await SeedUserAsync(mustChangeCredentials: false);

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new ChangeInitialCredentialsCommand(
            NewEmail: $"rotated-{Uid()}@test.local",
            NewUsername: $"user-{Uid()}",
            CurrentPassword: CurrentPassword,
            NewPassword: NewPassword));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.CredentialsChangeNotRequired", result.Error.Code);
    }

    /// <summary>
    /// The happy path: email and password change atomically, the flag clears, and the
    /// very next ordinary request — plus a login with the new credentials — succeeds.
    /// </summary>
    [Fact]
    public async Task InitialCredentials_success_rotates_credentials_and_unblocks_requests()
    {
        var user = await SeedUserAsync(mustChangeCredentials: true);
        var newEmail = $"rotated-{Uid()}@test.local";
        var newUsername = $"user-{Uid()}";

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new ChangeInitialCredentialsCommand(
            NewEmail: newEmail,
            NewUsername: newUsername,
            CurrentPassword: CurrentPassword,
            NewPassword: NewPassword));
        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error.Message}");

        await using var db = SeedDb();
        var updated = await db.Users.SingleAsync(u => u.Id == user.Id);
        Assert.Equal(newEmail, updated.Email);
        Assert.Equal(newUsername, updated.Username);
        Assert.False(updated.MustChangeCredentials);
        Assert.True(new PasswordHasher().VerifyPassword(NewPassword, updated.PasswordHash));

        await using var nextCtx = As(user.Id, newEmail);
        var profile = await nextCtx.Sender.Send(new GetMyProfileQuery());
        Assert.True(profile.IsSuccess, $"Expected profile query to succeed but got: {profile.Error.Message}");

        await using var loginCtx = AsAnon();
        var login = await loginCtx.Sender.Send(new LoginQuery(newEmail, NewPassword));
        Assert.True(login.IsSuccess, $"Expected login to succeed but got: {login.Error.Message}");
        Assert.False(login.Value!.MustChangeCredentials);
    }

    // ── Same-password guard on the regular password endpoints ───────────────

    /// <summary>
    /// Applies to every user, flagged or not: rotating to the identical password is a
    /// validation error, not a silent no-op.
    /// </summary>
    [Fact]
    public async Task ChangePassword_same_as_current_returns_validation_error()
    {
        var user = await SeedUserAsync(mustChangeCredentials: false);

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(
            new ChangePasswordCommand(CurrentPassword, CurrentPassword));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.PasswordUnchanged", result.Error.Code);
    }

    [Fact]
    public async Task UpdateMySecurity_same_as_current_returns_validation_error()
    {
        var user = await SeedUserAsync(mustChangeCredentials: false);

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new UpdateMySecurityCommand(
            CurrentPassword, CurrentPassword, CurrentPassword));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.PasswordUnchanged", result.Error.Code);
    }

    // ── Seeder ──────────────────────────────────────────────────────────────

    /// <summary>
    /// <see cref="DatabaseSeeder"/> flags the first platform admin so a deployment can't
    /// keep running on the publicly known development credentials. Other tests in the
    /// shared collection may already have created platform admins — the seeder no-ops
    /// while any exist, so they are temporarily stood down and restored afterwards.
    /// </summary>
    [Fact]
    public async Task DatabaseSeeder_creates_first_platform_admin_with_flag_set()
    {
        var adminId = Guid.Parse("00000000-0000-0000-0000-000000000100");
        var email = $"seeded-admin-{Uid()}@test.local";

        await using var db = SeedDb();
        var priorAdmins = await db.Users.Where(u => u.IsPlatformAdmin).ToListAsync();
        foreach (var admin in priorAdmins)
            admin.IsPlatformAdmin = false;
        await db.SaveChangesAsync();

        try
        {
            await DatabaseSeeder.SeedSuperAdminAsync(db, new PasswordHasher(), email, "SeedP@ss1234!");

            var seeded = await db.Users.SingleAsync(u => u.Id == adminId);
            Assert.Equal(email, seeded.Email);
            Assert.True(seeded.IsPlatformAdmin);
            Assert.True(seeded.MustChangeCredentials);
        }
        finally
        {
            db.MfaSettings.RemoveRange(db.MfaSettings.Where(m => m.UserId == adminId));
            db.NotificationSettings.RemoveRange(db.NotificationSettings.Where(n => n.UserId == adminId));
            db.WorkspaceMemberships.RemoveRange(db.WorkspaceMemberships.Where(m => m.UserId == adminId));
            var seededUser = await db.Users.SingleOrDefaultAsync(u => u.Id == adminId);
            if (seededUser is not null)
                db.Users.Remove(seededUser);
            foreach (var admin in priorAdmins)
                admin.IsPlatformAdmin = true;
            await db.SaveChangesAsync();
        }
    }

    // ── Helpers ─────────────────────────────────────────────────────────────

    private async Task<User> SeedUserAsync(bool mustChangeCredentials, string password = CurrentPassword, string? username = null)
    {
        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            Email = $"fcc-{Uid()}@test.local",
            FirstName = "Credentials User",
            Username = username,
            PasswordHash = new PasswordHasher().HashPassword(password),
            IsActive = true,
            EmailVerified = true,
            MustChangeCredentials = mustChangeCredentials,
            Mfa = new MfaSettings { UserId = userId },
            Notifications = new NotificationSettings { UserId = userId }
        };

        await using var db = SeedDb();
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    /// <summary>Flags a user and gives them a workspace membership plus a live refresh
    /// token — the minimum a refresh rotation needs to resolve a session workspace.</summary>
    private async Task<(User User, string PlainToken)> SeedFlaggedUserWithRefreshTokenAsync()
    {
        var user = await SeedUserAsync(mustChangeCredentials: true);
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"ws-{Uid()}" };
        var plainToken = $"tok-{Uid()}";

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = user.Id, WorkspaceId = workspace.Id,
            RoleId = UserRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        db.RefreshTokens.Add(new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            CurrentWorkspaceId = workspace.Id,
            SessionId = Guid.NewGuid(),
            TokenHash = Sha256(plainToken),
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(30),
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = "system"
        });
        await db.SaveChangesAsync();

        return (user, plainToken);
    }

    private async Task<bool> FlagStillSetAsync(Guid userId)
    {
        await using var db = SeedDb();
        return (await db.Users.SingleAsync(u => u.Id == userId)).MustChangeCredentials;
    }

    /// <summary>Replicates the SHA-256 hashing used by <c>TokenHasher</c>.</summary>
    private static string Sha256(string input)
    {
        var bytes = Encoding.UTF8.GetBytes(input);
        return Convert.ToHexString(SHA256.HashData(bytes));
    }
}
