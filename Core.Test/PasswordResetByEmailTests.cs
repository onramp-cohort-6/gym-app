using Microsoft.EntityFrameworkCore;
using Core.Application.Common.Email;
using Core.Application.Common.Interfaces;
using Core.Application.Features.Auth.Commands.ForgotPassword;
using Core.Application.Features.Auth.Commands.ResetPasswordWithCode;
using Core.Application.Features.Auth.Queries.Login;
using Core.Application.Features.Profile.Commands.ChangeEmail;
using Core.Application.Features.Settings.Queries.GetAppSettings;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// S10: self-service password reset by emailed code, the public flag that tells the login page
/// whether to show the link, and email-change re-verification.
/// </summary>
[Collection("Integration")]
public sealed class PasswordResetByEmailTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private const string OldPassword = "Str0ng!Passw0rd#1";
    private const string NewPassword = "N3w!Passw0rd#Better9";
    private static readonly Core.Infrastructure.Identity.PasswordHasher Hasher = new();

    // ── forgot password ────────────────────────────────────────────────────

    [Fact]
    public async Task Forgot_password_emails_a_reset_code_for_an_email_and_for_a_username()
    {
        var user = await SeedUserAsync(username: $"u{Uid()}");

        await using var byEmail = AsAnon();
        Assert.True((await byEmail.Sender.Send(new ForgotPasswordCommand(user.Email))).IsSuccess);
        var sent = byEmail.Get<CapturingEmailSender>();
        Assert.Equal(user.Email, sent.LastToEmail);
        Assert.Equal("Your App password reset code", sent.LastTemplate!.Subject);
        Assert.Matches(@"^\d{6}$", sent.LastTemplate.Variables["CODE"]);

        await BackdateAsync(user.Id);
        await using var byName = AsAnon();
        Assert.True((await byName.Sender.Send(new ForgotPasswordCommand(user.Username))).IsSuccess);
        Assert.Equal(user.Email, byName.Get<CapturingEmailSender>().LastToEmail);
    }

    [Fact]
    public async Task Forgot_password_answers_success_and_sends_nothing_for_unknown_inactive_or_emailless_accounts()
    {
        var inactive = await SeedUserAsync(active: false);

        await using var ctx = AsAnon();
        Assert.True((await ctx.Sender.Send(new ForgotPasswordCommand($"nobody-{Uid()}@test.local"))).IsSuccess);
        Assert.True((await ctx.Sender.Send(new ForgotPasswordCommand($"nobody{Uid()}"))).IsSuccess);
        Assert.True((await ctx.Sender.Send(new ForgotPasswordCommand(inactive.Email))).IsSuccess);

        Assert.Null(ctx.Get<CapturingEmailSender>().LastToEmail);
    }

    [Fact]
    public async Task Asking_twice_inside_the_cooldown_still_answers_success_but_sends_one_code()
    {
        var user = await SeedUserAsync();
        await using var first = AsAnon();
        Assert.True((await first.Sender.Send(new ForgotPasswordCommand(user.Email))).IsSuccess);
        var firstCode = first.Get<CapturingEmailSender>().LastTemplate!.Variables["CODE"];

        await using var second = AsAnon();
        Assert.True((await second.Sender.Send(new ForgotPasswordCommand(user.Email))).IsSuccess);

        Assert.Null(second.Get<CapturingEmailSender>().LastTemplate);   // cooldown: nothing new went out
        await using var db = SeedDb();
        Assert.Equal(1, db.PasswordResetCodes.Count(c => c.UserId == user.Id));
        Assert.NotEmpty(firstCode);
    }

    [Fact]
    public async Task Both_endpoints_are_refused_with_Feature_Disabled_while_email_is_inactive()
    {
        var user = await SeedUserAsync();
        await using var ctx = AsAnonWithInactiveServices();

        Assert.Equal("Feature.Disabled", (await ctx.Sender.Send(new ForgotPasswordCommand(user.Email))).Error.Code);
        Assert.Equal("Feature.Disabled",
            (await ctx.Sender.Send(new ResetPasswordWithCodeCommand(user.Email, "123456", NewPassword))).Error.Code);
    }

    // ── reset with code ────────────────────────────────────────────────────

    [Fact]
    public async Task The_emailed_code_sets_the_new_password_signs_every_session_out_and_works_once()
    {
        var user = await SeedUserAsync(verified: false, mustChangePassword: true);
        await SeedSessionAsync(user.Id);
        var code = await RequestCodeAsync(user);

        await using var ctx = AsAnon();
        var reset = await ctx.Sender.Send(new ResetPasswordWithCodeCommand(user.Email, code, NewPassword));
        Assert.True(reset.IsSuccess, reset.Error.Message);

        await using var db = SeedDb();
        var row = db.Users.Single(u => u.Id == user.Id);
        Assert.True(Hasher.VerifyPassword(NewPassword, row.PasswordHash));
        Assert.True(row.EmailVerified);          // the code proved the mailbox
        Assert.False(row.MustChangePassword);    // they just chose it themselves
        Assert.All(db.RefreshTokens.Where(t => t.UserId == user.Id), t => Assert.True(t.IsRevoked));
        Assert.True(await db.ActivityLogs.AnyAsync(a => a.Action == "PasswordResetByEmail" && a.EntityId == user.Id));

        // The new password signs in; the old one no longer does.
        await using var login = AsAnon();
        Assert.True((await login.Sender.Send(new LoginQuery(user.Email, NewPassword))).IsSuccess);
        await using var oldLogin = AsAnon();
        Assert.False((await oldLogin.Sender.Send(new LoginQuery(user.Email, OldPassword))).IsSuccess);

        // One use only.
        await using var again = AsAnon();
        Assert.Equal("Auth.InvalidResetCode",
            (await again.Sender.Send(new ResetPasswordWithCodeCommand(user.Email, code, NewPassword + "x"))).Error.Code);
    }

    [Fact]
    public async Task A_wrong_code_is_refused_and_five_wrong_guesses_burn_the_real_one()
    {
        var user = await SeedUserAsync();
        var code = await RequestCodeAsync(user);
        var wrong = code == "000000" ? "000001" : "000000";

        for (var i = 0; i < PasswordResetCode.MaxAttempts; i++)
        {
            await using var attempt = AsAnon();
            Assert.Equal("Auth.InvalidResetCode",
                (await attempt.Sender.Send(new ResetPasswordWithCodeCommand(user.Email, wrong, NewPassword))).Error.Code);
        }

        await using var late = AsAnon();
        Assert.Equal("Auth.InvalidResetCode",
            (await late.Sender.Send(new ResetPasswordWithCodeCommand(user.Email, code, NewPassword))).Error.Code);

        await using var db = SeedDb();
        Assert.True(Hasher.VerifyPassword(OldPassword, db.Users.Single(u => u.Id == user.Id).PasswordHash));
    }

    [Fact]
    public async Task An_unknown_account_gets_the_same_error_as_a_wrong_code()
    {
        await using var ctx = AsAnon();

        var result = await ctx.Sender.Send(new ResetPasswordWithCodeCommand($"ghost-{Uid()}@test.local", "123456", NewPassword));

        Assert.Equal("Auth.InvalidResetCode", result.Error.Code);
    }

    [Fact]
    public async Task A_weak_new_password_is_refused_before_the_code_is_touched()
    {
        var user = await SeedUserAsync();
        var code = await RequestCodeAsync(user);

        await using var weak = AsAnon();
        var refused = await weak.Sender.Send(new ResetPasswordWithCodeCommand(user.Email, code, "short"));
        Assert.False(refused.IsSuccess);
        Assert.NotEqual("Auth.InvalidResetCode", refused.Error.Code);

        // The code is still good for a proper password.
        await using var ok = AsAnon();
        Assert.True((await ok.Sender.Send(new ResetPasswordWithCodeCommand(user.Email, code, NewPassword))).IsSuccess);
    }

    // ── the public flag and email change ───────────────────────────────────

    [Fact]
    public async Task The_public_settings_say_whether_the_forgot_password_link_should_show()
    {
        await using var active = AsAnon();
        Assert.True((await active.Sender.Send(new GetAppSettingsQuery())).Value!.PasswordResetByEmail);

        await using var inactive = AsAnonWithInactiveServices();
        Assert.False((await inactive.Sender.Send(new GetAppSettingsQuery())).Value!.PasswordResetByEmail);
    }

    [Fact]
    public async Task Changing_an_email_makes_it_unverified_and_sends_a_code_to_the_new_address()
    {
        var admin = await SeedUserAsync(platformAdmin: true);
        var newEmail = $"moved-{Uid()}@test.local";
        await using var ctx = As(admin.Id, admin.Email);

        var result = await ctx.Sender.Send(new ChangeEmailCommand(newEmail, OldPassword));

        Assert.True(result.IsSuccess, result.Error.Message);
        await using var db = SeedDb();
        var row = db.Users.Single(u => u.Id == admin.Id);
        Assert.Equal(newEmail, row.Email);
        Assert.False(row.EmailVerified);
        Assert.Equal(newEmail, ctx.Get<CapturingEmailSender>().LastToEmail);
    }

    // ── helpers ────────────────────────────────────────────────────────────

    private async Task<string> RequestCodeAsync(User user)
    {
        await using var ctx = AsAnon();
        Assert.True((await ctx.Sender.Send(new ForgotPasswordCommand(user.Email))).IsSuccess);
        return ctx.Get<CapturingEmailSender>().LastTemplate!.Variables["CODE"];
    }

    private async Task BackdateAsync(Guid userId)
    {
        await using var db = SeedDb();
        await db.PasswordResetCodes.Where(c => c.UserId == userId)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.CreatedAt, DateTimeOffset.UtcNow.AddMinutes(-5)));
    }

    private async Task SeedSessionAsync(Guid userId)
    {
        await using var db = SeedDb();
        db.RefreshTokens.Add(new RefreshToken
        {
            Id = Guid.NewGuid(), UserId = userId, TokenHash = $"t-{Guid.NewGuid():N}", SessionId = Guid.NewGuid(),
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(7),
        });
        await db.SaveChangesAsync();
    }

    private async Task<User> SeedUserAsync(
        bool verified = true, bool platformAdmin = false, bool active = true,
        bool mustChangePassword = false, string? username = null)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id,
            Email = $"s10-{Uid()}@test.local",
            Username = username,
            FirstName = "S10",
            LastName = "User",
            PasswordHash = Hasher.HashPassword(OldPassword),
            IsPlatformAdmin = platformAdmin,
            IsActive = active,
            EmailVerified = verified,
            MustChangePassword = mustChangePassword,
            Mfa = new MfaSettings { UserId = id },
            Notifications = new NotificationSettings { UserId = id },
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        var home = new Workspace { Id = Guid.NewGuid(), Name = $"home-{Uid()}", Kind = WorkspaceKind.Personal };
        db.Workspaces.Add(home);
        user.LastWorkspaceId = home.Id;
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = id, WorkspaceId = home.Id, RoleId = AdminRoleId,
            IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
        return user;
    }
}
