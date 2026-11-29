using Microsoft.EntityFrameworkCore;
using Core.Application.Common;
using Core.Application.Features.Account.Commands.EnableMfa;
using Core.Application.Features.Account.Commands.ResendEmailVerification;
using Core.Application.Features.Account.Commands.UpdateMySecurity;
using Core.Application.Features.Account.Queries.ExportMyData;
using Core.Application.Features.Account.Queries.GetMyProfile;
using Core.Application.Features.ActivityLog.Queries.GetActivityLog;
using Core.Application.Features.Auth.Queries.Login;
using Core.Application.Features.Users.Commands.CreateUser;
using Core.Application.Features.Users.Queries.GetUsers;
using Core.Domain.Identity;
using Core.Infrastructure.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// S4b: a user may have no email (username-only). Every path that used to assume an email must
/// tolerate its absence — above all the caller context, which used to reject a caller whose
/// token carried no email claim.
/// </summary>
[Collection("Integration")]
public sealed class OptionalEmailTests(PgContainerFixture pg) : IntegrationTestBase(pg), IAsyncLifetime
{
    private const string Password = "Str0ng!Passw0rd#1";
    private static readonly PasswordHasher Hasher = new();

    public async Task InitializeAsync() => await SetRequireEmailVerificationAsync(false);

    public async Task DisposeAsync() => await SetRequireEmailVerificationAsync(false);

    private async Task SetRequireEmailVerificationAsync(bool on)
    {
        await using var db = SeedDb();
        var settings = await db.AppSettings.SingleAsync(a => a.Id == AppSettings.SingletonId);
        settings.RequireEmailVerification = on;
        await db.SaveChangesAsync();
    }

    // ── creating ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task A_platform_admin_creates_a_username_only_user()
    {
        var (workspace, admin) = await SeedWorkspaceWithAdminAsync();
        var username = $"nomail{Uid()}";

        await using var ctx = As(admin.Id, admin.Email!);
        var created = await ctx.Sender.Send(new CreateUserCommand(
            Email: null, Password, "No", "Mail", UserRoleId, workspace.Id, Username: username));
        Assert.True(created.IsSuccess, created.IsSuccess ? "" : created.Error.Message);

        await using var db = SeedDb();
        var user = await db.Users.SingleAsync(u => u.Id == created.Value);
        Assert.Null(user.Email);
        Assert.Equal(username, user.Username);
    }

    [Fact]
    public async Task Creating_a_user_with_neither_email_nor_username_is_refused()
    {
        var (workspace, admin) = await SeedWorkspaceWithAdminAsync();

        await using var ctx = As(admin.Id, admin.Email!);
        var result = await ctx.Sender.Send(new CreateUserCommand(
            Email: null, Password, "No", "Id", UserRoleId, workspace.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
    }

    [Fact]
    public async Task Several_users_without_an_email_do_not_collide()
    {
        var (workspace, admin) = await SeedWorkspaceWithAdminAsync();

        await using var ctx = As(admin.Id, admin.Email!);
        var a = await ctx.Sender.Send(new CreateUserCommand(null, Password, "A", "One", UserRoleId, workspace.Id, Username: $"a{Uid()}"));
        var b = await ctx.Sender.Send(new CreateUserCommand(null, Password, "B", "Two", UserRoleId, workspace.Id, Username: $"b{Uid()}"));

        Assert.True(a.IsSuccess && b.IsSuccess);
    }

    [Fact]
    public async Task A_supplied_email_must_still_be_valid_and_unique()
    {
        var (workspace, admin) = await SeedWorkspaceWithAdminAsync();
        var email = $"dup-{Uid()}@test.local";

        await using var ctx = As(admin.Id, admin.Email!);
        Assert.True((await ctx.Sender.Send(new CreateUserCommand(email, Password, "D", "One", UserRoleId, workspace.Id))).IsSuccess);
        var dup = await ctx.Sender.Send(new CreateUserCommand(email, Password, "D", "Two", UserRoleId, workspace.Id));
        Assert.Equal("Users.EmailAlreadyExists", dup.Error.Code);

        var bad = await ctx.Sender.Send(new CreateUserCommand("not-an-email", Password, "B", "Ad", UserRoleId, workspace.Id));
        Assert.Equal(ErrorType.Validation, bad.Error.Type);
    }

    // ── signing in and using the session ─────────────────────────────────────

    [Fact]
    public async Task A_username_only_user_signs_in_and_the_token_carries_no_email()
    {
        var user = await SeedUsernameOnlyAsync();

        await using var anon = AsAnon();
        var login = await anon.Sender.Send(new LoginQuery(null, Password, user.Username));

        Assert.True(login.IsSuccess, login.IsSuccess ? "" : login.Error.Message);
        var jwt = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler().ReadJwtToken(login.Value!.AccessToken);
        Assert.DoesNotContain(jwt.Claims, c => c.Type == "email");
        Assert.Contains(jwt.Claims, c => c.Type == "sub" && c.Value == user.Id.ToString());
    }

    [Fact]
    public async Task The_caller_context_works_without_an_email_claim()
    {
        var user = await SeedUsernameOnlyAsync();

        // An empty email is what CurrentUserService reports when the token has no email claim.
        await using var ctx = As(user.Id, "");
        var profile = await ctx.Sender.Send(new GetMyProfileQuery());

        Assert.True(profile.IsSuccess, profile.IsSuccess ? "" : profile.Error.Message);
        Assert.Null(profile.Value!.Email);
    }

    [Fact]
    public async Task The_data_export_the_activity_feed_and_the_user_list_tolerate_a_missing_email()
    {
        var (workspace, admin) = await SeedWorkspaceWithAdminAsync();
        var user = await SeedUsernameOnlyAsync(workspace);

        await using var self = As(user.Id, "");
        var export = await self.Sender.Send(new ExportMyDataQuery());
        Assert.True(export.IsSuccess, export.IsSuccess ? "" : export.Error.Message);
        Assert.Null(export.Value!.Profile.Email);

        await using var adminCtx = As(admin.Id, admin.Email!);
        var users = await adminCtx.Sender.Send(new GetUsersQuery(workspace.Id));
        Assert.True(users.IsSuccess, users.IsSuccess ? "" : users.Error.Message);
        Assert.Contains(users.Value!.Items, u => u.Id == user.Id && u.Email is null);

        var feed = await adminCtx.Sender.Send(new GetActivityLogQuery(user.Id, null, null, null, null, null, null, 1, 20));
        Assert.True(feed.IsSuccess, feed.IsSuccess ? "" : feed.Error.Message);
    }

    // ── gates that used to assume an email ───────────────────────────────────

    [Fact]
    public async Task The_verified_email_gate_does_not_lock_out_a_user_with_no_email()
    {
        await SetRequireEmailVerificationAsync(true);
        var noEmail = await SeedUsernameOnlyAsync();
        var unverified = await SeedUnverifiedWithEmailAsync();

        // The gate still blocks an ordinary unverified user ...
        await using (var ctx = As(unverified.Id, unverified.Email!))
        {
            var blocked = await ctx.Sender.Send(new UpdateMySecurityCommand(Password, "N3w!Passw0rd#2", "N3w!Passw0rd#2"));
            Assert.Equal("Auth.EmailNotVerified", blocked.Error.Code);
        }

        // ... but a user with no email has nothing to verify and is not locked out.
        await using var free = As(noEmail.Id, "");
        var result = await free.Sender.Send(new UpdateMySecurityCommand(Password, "N3w!Passw0rd#2", "N3w!Passw0rd#2"));
        Assert.True(result.IsSuccess, result.IsSuccess ? "" : result.Error.Message);
    }

    [Fact]
    public async Task Email_mfa_cannot_be_enabled_without_an_email()
    {
        var user = await SeedUsernameOnlyAsync();

        await using var ctx = As(user.Id, "");
        var result = await ctx.Sender.Send(new EnableMfaCommand(MfaChannel.Email));

        Assert.False(result.IsSuccess);
        Assert.Equal("Mfa.EmailRequired", result.Error.Code);
    }

    [Fact]
    public async Task Totp_can_still_be_enrolled_without_an_email()
    {
        var user = await SeedUsernameOnlyAsync();

        await using var ctx = As(user.Id, "");
        var result = await ctx.Sender.Send(new EnableMfaCommand(MfaChannel.Totp));

        Assert.True(result.IsSuccess, result.IsSuccess ? "" : result.Error.Message);
        Assert.Contains(user.Username!, result.Value!.ProvisioningUri);
    }

    [Fact]
    public async Task Resending_a_verification_email_to_an_account_without_an_email_is_refused_cleanly()
    {
        var user = await SeedUsernameOnlyAsync();

        await using var ctx = As(user.Id, "");
        var result = await ctx.Sender.Send(new ResendEmailVerificationCommand());

        Assert.False(result.IsSuccess);
        Assert.Equal("Email.NotSet", result.Error.Code);
    }

    // ── helpers ───────────────────────────────────────────────────────────────

    private async Task<(Workspace Workspace, User Admin)> SeedWorkspaceWithAdminAsync()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"s4b-{Uid()}" };
        var admin = NewUser($"s4b-admin-{Uid()}@test.local", platformAdmin: true);
        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.Add(admin);
        db.WorkspaceMemberships.Add(Membership(admin.Id, workspace.Id, AdminRoleId));
        await db.SaveChangesAsync();
        return (workspace, admin);
    }

    private async Task<User> SeedUsernameOnlyAsync(Workspace? workspace = null)
    {
        workspace ??= new Workspace { Id = Guid.NewGuid(), Name = $"s4b-{Uid()}" };
        var user = NewUser(email: null, platformAdmin: false);
        user.Username = $"user{Uid()}";
        await using var db = SeedDb();
        if (!await db.Workspaces.AnyAsync(w => w.Id == workspace.Id))
            db.Workspaces.Add(workspace);
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(Membership(user.Id, workspace.Id, UserRoleId));
        user.LastWorkspaceId = workspace.Id;
        await db.SaveChangesAsync();
        return user;
    }

    private async Task<User> SeedUnverifiedWithEmailAsync()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"s4b-{Uid()}" };
        var user = NewUser($"s4b-unv-{Uid()}@test.local", platformAdmin: false);
        user.EmailVerified = false;
        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(Membership(user.Id, workspace.Id, UserRoleId));
        user.LastWorkspaceId = workspace.Id;
        await db.SaveChangesAsync();
        return user;
    }

    private static User NewUser(string? email, bool platformAdmin)
    {
        var id = Guid.NewGuid();
        return new User
        {
            Id = id,
            Email = email,
            FirstName = "S4b",
            LastName = "User",
            PasswordHash = Hasher.HashPassword(Password),
            IsPlatformAdmin = platformAdmin,
            IsActive = true,
            EmailVerified = email is not null,   // a user with no email is never "verified"
            Mfa = new MfaSettings { UserId = id },
            Notifications = new NotificationSettings { UserId = id },
        };
    }

    private static WorkspaceMembership Membership(Guid userId, Guid workspaceId, Guid roleId) => new()
    {
        Id = Guid.NewGuid(), UserId = userId, WorkspaceId = workspaceId,
        RoleId = roleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
    };
}
