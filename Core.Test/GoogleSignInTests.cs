using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Core.Application.Common;
using Core.Application.Common.Features;
using Core.Application.Common.Policy;
using Core.Application.Features.Auth.Commands.ForgotPassword;
using Core.Application.Features.Auth.Commands.ResetPasswordWithCode;
using Core.Application.Features.Auth.Commands.SendMfaCode;
using Core.Application.Features.Auth.Commands.SignInWithGoogle;
using Core.Application.Features.Auth.Commands.VerifyMfa;
using Core.Application.Features.Auth.Queries.Login;
using Core.Application.Features.ExternalLogins.Commands.LinkGoogleAccount;
using Core.Application.Features.ExternalLogins.Commands.UnlinkExternalLogin;
using Core.Application.Features.ExternalLogins.Queries.GetMyExternalLogins;
using Core.Application.Features.Settings.Queries.GetAppSettings;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Plan.md Phase 9: Google sign-in. Every test uses <see cref="FakeGoogleTokenValidator"/> (no network, no Google
/// keys), so what is verified here is OUR side of the contract: which identity may sign in, create or link an
/// account, that MFA and the account safeguards are never bypassed, and the unlink guards. The real validator is
/// covered in <see cref="GoogleTokenValidatorTests"/> and by the HTTP tests in <see cref="GoogleSignInHttpTests"/>.
/// </summary>
[Collection("Integration")]
public sealed class GoogleSignInTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private const string Password = "Str0ng!Passw0rd#1";
    private const string NewPassword = "N3w!Passw0rd#Better9";
    private static readonly Core.Infrastructure.Identity.PasswordHasher Hasher = new();

    // ── sign-in: new account ───────────────────────────────────────────────

    /// <summary>An unknown verified Google identity creates an ordinary account (Personal workspace, Admin, verified email, no password) and signs it in.</summary>
    [Fact]
    public async Task A_new_google_identity_creates_an_account_with_a_personal_workspace_and_signs_in()
    {
        var sub = $"sub-{Uid()}";
        var email = $"new-{Uid()}@test.local";

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new SignInWithGoogleCommand(FakeGoogleTokenValidator.Token(sub, email, first: "Gina", last: "Green"), FakeGoogleTokenValidator.TestNonce));

        Assert.True(result.IsSuccess, result.IsSuccess ? "" : result.Error.Message);
        Assert.False(result.Value!.RequiresMfa);
        Assert.NotEmpty(result.Value.AccessToken);
        Assert.NotEmpty(result.Value.RefreshToken);

        await using var db = SeedDb();
        var user = await db.Users.SingleAsync(u => u.Email == email);
        Assert.True(user.EmailVerified);
        Assert.False(user.HasLocalPassword);
        Assert.Equal("Gina", user.FirstName);
        var membership = await db.WorkspaceMemberships.Include(m => m.Workspace).SingleAsync(m => m.UserId == user.Id);
        Assert.Equal(WorkspaceKind.Personal, membership.Workspace.Kind);
        Assert.Equal(AdminRoleId, membership.RoleId);
        var claims = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler().ReadJwtToken(result.Value.AccessToken).Claims;
        Assert.DoesNotContain(claims, c => c.Type == "permission" && PermissionCatalog.Gym.Contains(c.Value));
        var link = await db.ExternalLogins.SingleAsync(l => l.UserId == user.Id);
        Assert.Equal(("google", sub, email), (link.Provider, link.Subject, link.Email));
        Assert.True(await db.ActivityLogs.AnyAsync(a => a.EntityType == "ExternalLogin" && a.Action == "Linked" && a.UserId == user.Id));
        Assert.True(await db.ActivityLogs.AnyAsync(a => a.EntityType == "Auth" && a.Action == "LoggedIn" && a.UserId == user.Id));
    }

    /// <summary>The account has a random, unknowable password: nobody can sign in to it with a password until they choose one.</summary>
    [Fact]
    public async Task A_google_created_account_cannot_be_entered_with_any_password()
    {
        var email = $"nopw-{Uid()}@test.local";
        await using (var ctx = AsAnon())
            Assert.True((await ctx.Sender.Send(new SignInWithGoogleCommand(FakeGoogleTokenValidator.Token($"sub-{Uid()}", email), FakeGoogleTokenValidator.TestNonce))).IsSuccess);

        await using var login = AsAnon();
        var result = await login.Sender.Send(new LoginQuery(email, Password));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.InvalidCredentials", result.Error.Code);
    }

    /// <summary>Public sign-up closed means closed for Google too, and nothing is written.</summary>
    [Fact]
    public async Task A_new_identity_is_refused_while_public_sign_up_is_closed()
    {
        var email = $"closed-{Uid()}@test.local";
        await SetPlatformFeatureAsync(FeatureRegistry.Keys.SignUp, false);
        try
        {
            await using var ctx = AsAnon();
            var result = await ctx.Sender.Send(new SignInWithGoogleCommand(FakeGoogleTokenValidator.Token($"sub-{Uid()}", email), FakeGoogleTokenValidator.TestNonce));

            Assert.Equal("Auth.SignUpClosed", result.Error.Code);
            await using var db = SeedDb();
            Assert.False(await db.Users.AnyAsync(u => u.Email == email));
        }
        finally
        {
            await ResetFeatureSwitchesAsync();
        }
    }

    // ── sign-in: returning / linking ───────────────────────────────────────

    /// <summary>A known (provider, sub) signs the same user in, whatever email Google reports today.</summary>
    [Fact]
    public async Task A_returning_identity_signs_in_by_subject_even_if_its_email_changed()
    {
        var user = await SeedUserAsync();
        var sub = $"sub-{Uid()}";
        await LinkAsync(user.Id, sub);

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new SignInWithGoogleCommand(FakeGoogleTokenValidator.Token(sub, $"renamed-{Uid()}@test.local"), FakeGoogleTokenValidator.TestNonce));

        Assert.True(result.IsSuccess);
        Assert.NotEmpty(result.Value!.AccessToken);
        await using var db = SeedDb();
        Assert.Equal(1, await db.ExternalLogins.CountAsync(l => l.UserId == user.Id));
    }

    /// <summary>Even an unverified email cannot hurt a returning identity: it matches on the subject, never the email.</summary>
    [Fact]
    public async Task A_returning_identity_does_not_need_the_email_claim_to_be_verified()
    {
        var user = await SeedUserAsync();
        var sub = $"sub-{Uid()}";
        await LinkAsync(user.Id, sub);

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new SignInWithGoogleCommand(FakeGoogleTokenValidator.Token(sub, user.Email, emailVerified: false), FakeGoogleTokenValidator.TestNonce));

        Assert.True(result.IsSuccess);
    }

    /// <summary>A verified Google email that matches a verified local account links to it instead of creating a second user.</summary>
    [Fact]
    public async Task A_verified_email_links_to_the_existing_verified_account()
    {
        var user = await SeedUserAsync(verified: true);
        var sub = $"sub-{Uid()}";

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new SignInWithGoogleCommand(FakeGoogleTokenValidator.Token(sub, user.Email!.ToUpperInvariant()), FakeGoogleTokenValidator.TestNonce));

        Assert.True(result.IsSuccess, result.IsSuccess ? "" : result.Error.Message);
        await using var db = SeedDb();
        var link = await db.ExternalLogins.SingleAsync(l => l.Subject == sub);
        Assert.Equal(user.Id, link.UserId);
        Assert.Equal(1, await db.Users.CountAsync(u => u.Email == user.Email));
        Assert.True((await db.Users.SingleAsync(u => u.Id == user.Id)).HasLocalPassword);   // the password still works
    }

    /// <summary>
    /// A local account whose email nobody verified is NOT handed to whoever holds the mailbox at Google: that is
    /// the pre-hijack route (someone registers with a victim's address, then waits).
    /// </summary>
    [Fact]
    public async Task An_existing_account_with_an_unverified_email_is_never_auto_linked()
    {
        var user = await SeedUserAsync(verified: false);

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new SignInWithGoogleCommand(FakeGoogleTokenValidator.Token($"sub-{Uid()}", user.Email), FakeGoogleTokenValidator.TestNonce));

        Assert.Equal("Auth.ExternalAccountExists", result.Error.Code);
        await using var db = SeedDb();
        Assert.False(await db.ExternalLogins.AnyAsync(l => l.UserId == user.Id));
    }

    /// <summary>The platform admin (and a support user) is never linked by email; they connect Google from account settings while signed in.</summary>
    [Fact]
    public async Task A_platform_admin_or_support_user_is_never_auto_linked_by_email()
    {
        var admin = await SeedUserAsync(platformAdmin: true);
        var assistant = await SeedUserAsync(assistant: true);

        foreach (var user in new[] { admin, assistant })
        {
            await using var ctx = AsAnon();
            var result = await ctx.Sender.Send(new SignInWithGoogleCommand(FakeGoogleTokenValidator.Token($"sub-{Uid()}", user.Email), FakeGoogleTokenValidator.TestNonce));
            Assert.Equal("Auth.ExternalAccountExists", result.Error.Code);
        }

        await using var db = SeedDb();
        Assert.False(await db.ExternalLogins.AnyAsync(l => l.UserId == admin.Id || l.UserId == assistant.Id));
    }

    /// <summary>An account already tied to one Google identity is not silently re-pointed at another one with the same email.</summary>
    [Fact]
    public async Task A_second_google_identity_with_the_same_email_does_not_replace_the_first_link()
    {
        var user = await SeedUserAsync();
        await LinkAsync(user.Id, $"sub-{Uid()}");

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new SignInWithGoogleCommand(FakeGoogleTokenValidator.Token($"sub-{Uid()}", user.Email), FakeGoogleTokenValidator.TestNonce));

        Assert.Equal("Auth.ExternalAccountExists", result.Error.Code);
    }

    // ── refusals ───────────────────────────────────────────────────────────

    /// <summary>An unverified Google email neither links nor creates; nothing is written.</summary>
    [Fact]
    public async Task An_unverified_google_email_is_refused_and_creates_nothing()
    {
        var email = $"unverified-{Uid()}@test.local";

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new SignInWithGoogleCommand(FakeGoogleTokenValidator.Token($"sub-{Uid()}", email, emailVerified: false), FakeGoogleTokenValidator.TestNonce));

        Assert.Equal("Auth.ExternalEmailUnverified", result.Error.Code);
        await using var db = SeedDb();
        Assert.False(await db.Users.AnyAsync(u => u.Email == email));
    }

    /// <summary>A token whose nonce claim differs from (or lacks) the nonce the client sent is a 401, creates nothing and links nothing.</summary>
    [Fact]
    public async Task A_token_with_a_wrong_or_missing_nonce_is_refused_for_sign_in_and_link()
    {
        var email = $"nonce-{Uid()}@test.local";
        const string other = "another-nonce-0123456789abc";

        await using var anon = AsAnon();
        var wrong = await anon.Sender.Send(new SignInWithGoogleCommand(
            FakeGoogleTokenValidator.Token($"sub-{Uid()}", email, nonce: other), FakeGoogleTokenValidator.TestNonce));
        var none = await anon.Sender.Send(new SignInWithGoogleCommand(
            FakeGoogleTokenValidator.Token($"sub-{Uid()}", email, nonce: ""), FakeGoogleTokenValidator.TestNonce));

        Assert.Equal("Auth.InvalidExternalToken", wrong.Error.Code);
        Assert.Equal("Auth.InvalidExternalToken", none.Error.Code);
        await using var db = SeedDb();
        Assert.False(await db.Users.AnyAsync(u => u.Email == email));

        var user = await SeedUserAsync();
        await using var ctx = As(user.Id, user.Email!);
        var link = await ctx.Sender.Send(new LinkGoogleAccountCommand(
            FakeGoogleTokenValidator.Token($"sub-{Uid()}", user.Email, nonce: other), FakeGoogleTokenValidator.TestNonce));
        Assert.Equal("Auth.InvalidExternalToken", link.Error.Code);
    }

    /// <summary>A missing, too short or non URL-safe nonce is rejected by validation (422) before the token is even looked at.</summary>
    [Theory]
    [InlineData("")]
    [InlineData("short")]
    [InlineData("has spaces in it 0123456789")]
    public async Task A_malformed_nonce_is_a_validation_error(string nonce)
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new SignInWithGoogleCommand(FakeGoogleTokenValidator.Token($"sub-{Uid()}", "x@test.local"), nonce));

        Assert.Equal(ErrorType.Validation, result.Error.Type);
    }

    /// <summary>A token the validator rejects (forged, expired, wrong audience) is a 401 and changes nothing.</summary>
    [Fact]
    public async Task A_token_that_fails_validation_is_a_401()
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new SignInWithGoogleCommand("forged", FakeGoogleTokenValidator.TestNonce));

        Assert.Equal("Auth.InvalidExternalToken", result.Error.Code);
        Assert.Equal(ErrorType.Unauthorized, result.Error.Type);
    }

    /// <summary>A deactivated account is refused even with a valid Google proof.</summary>
    [Fact]
    public async Task A_deactivated_account_is_refused()
    {
        var user = await SeedUserAsync(active: false);
        var sub = $"sub-{Uid()}";
        await LinkAsync(user.Id, sub);

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new SignInWithGoogleCommand(FakeGoogleTokenValidator.Token(sub, user.Email), FakeGoogleTokenValidator.TestNonce));

        Assert.Equal("Auth.AccountDeactivated", result.Error.Code);
    }

    /// <summary>The brute-force lock applies to Google sign-in too.</summary>
    [Fact]
    public async Task A_locked_out_account_is_refused()
    {
        var user = await SeedUserAsync();
        var sub = $"sub-{Uid()}";
        await LinkAsync(user.Id, sub);
        await using (var db = SeedDb())
            await db.Users.Where(u => u.Id == user.Id).ExecuteUpdateAsync(s => s.SetProperty(u => u.LockedUntil, DateTimeOffset.UtcNow.AddMinutes(10)));

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new SignInWithGoogleCommand(FakeGoogleTokenValidator.Token(sub, user.Email), FakeGoogleTokenValidator.TestNonce));

        Assert.Equal("Auth.InvalidExternalLogin", result.Error.Code);
    }

    // ── MFA is never bypassed ──────────────────────────────────────────────

    /// <summary>A user with MFA gets a challenge, never a session, and finishes through the ordinary MFA endpoints.</summary>
    [Fact]
    public async Task A_user_with_mfa_gets_a_challenge_and_no_session_until_the_code_is_verified()
    {
        var user = await SeedUserAsync();
        var sub = $"sub-{Uid()}";
        await LinkAsync(user.Id, sub);
        await EnableEmailMfaAsync(user.Id);

        await using var signIn = AsAnon();
        var result = await signIn.Sender.Send(new SignInWithGoogleCommand(FakeGoogleTokenValidator.Token(sub, user.Email), FakeGoogleTokenValidator.TestNonce));

        Assert.True(result.IsSuccess);
        Assert.True(result.Value!.RequiresMfa);
        Assert.Empty(result.Value.AccessToken);
        Assert.Empty(result.Value.RefreshToken);
        Assert.Contains(MfaChannel.Email, result.Value.AvailableChannels!);
        await using (var db = SeedDb())
            Assert.False(await db.RefreshTokens.AnyAsync(t => t.UserId == user.Id));   // no session exists yet

        await using var send = AsAnon();
        var sent = await send.Sender.Send(new SendMfaCodeCommand(result.Value.MfaChallengeToken, MfaChannel.Email));
        Assert.True(sent.IsSuccess, sent.Error.Code);
        var code = Regex.Match(send.Get<CapturingEmailSender>().LastBody!, @"code is: (\d{6})").Groups[1].Value;

        await using var verify = AsAnon();
        var verified = await verify.Sender.Send(new VerifyMfaCommand(result.Value.MfaChallengeToken, code, MfaChannel.Email));
        Assert.True(verified.IsSuccess, verified.Error.Code);
        Assert.NotEmpty(verified.Value!.AccessToken);
    }

    /// <summary>Auto-linking by email also lands in the MFA challenge: matching a mailbox never grants a session to an account with MFA.</summary>
    [Fact]
    public async Task Linking_by_email_to_an_account_with_mfa_still_requires_the_second_factor()
    {
        var user = await SeedUserAsync();
        await EnableEmailMfaAsync(user.Id);

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new SignInWithGoogleCommand(FakeGoogleTokenValidator.Token($"sub-{Uid()}", user.Email), FakeGoogleTokenValidator.TestNonce));

        Assert.True(result.Value!.RequiresMfa);
        Assert.Empty(result.Value.AccessToken);
    }

    /// <summary>The forced credential rotation still applies: a flagged account is signed in WITH the flag, which the pipeline then enforces.</summary>
    [Fact]
    public async Task The_forced_credentials_flag_is_carried_into_the_session()
    {
        var user = await SeedUserAsync(mustChangeCredentials: true);
        var sub = $"sub-{Uid()}";
        await LinkAsync(user.Id, sub);

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new SignInWithGoogleCommand(FakeGoogleTokenValidator.Token(sub, user.Email), FakeGoogleTokenValidator.TestNonce));

        Assert.True(result.IsSuccess);
        Assert.True(result.Value!.MustChangeCredentials);
    }

    // ── gating ─────────────────────────────────────────────────────────────

    /// <summary>With no client id configured (the shipped default) every Google endpoint answers 403 Feature.Disabled.</summary>
    [Fact]
    public async Task Everything_is_refused_with_Feature_Disabled_while_google_is_not_configured()
    {
        var user = await SeedUserAsync();

        await using var anon = AsAnonWithInactiveServices();
        Assert.Equal("Feature.Disabled", (await anon.Sender.Send(new SignInWithGoogleCommand(FakeGoogleTokenValidator.Token($"sub-{Uid()}", "x@test.local"), FakeGoogleTokenValidator.TestNonce))).Error.Code);

        await using var link = AsWithInactiveServices(user.Id, user.Email!);
        Assert.Equal("Feature.Disabled", (await link.Sender.Send(new LinkGoogleAccountCommand(FakeGoogleTokenValidator.Token($"sub-{Uid()}", user.Email), FakeGoogleTokenValidator.TestNonce))).Error.Code);
    }

    /// <summary>The public settings flag follows the configuration: off by default, on (with the client id) when set.</summary>
    [Fact]
    public async Task The_public_settings_flag_follows_the_configuration()
    {
        await using var off = AsAnonWithInactiveServices();
        var offSettings = (await off.Sender.Send(new GetAppSettingsQuery())).Value!;
        Assert.False(offSettings.GoogleSignIn);
        Assert.Null(offSettings.GoogleClientId);

        await using var on = AsAnon();
        var onSettings = (await on.Sender.Send(new GetAppSettingsQuery())).Value!;
        Assert.True(onSettings.GoogleSignIn);
        Assert.Equal(FakeGoogleTokenValidator.TestClientId, onSettings.GoogleClientId);
        Assert.True((await on.Get<IOrganisationPolicy>().GetSnapshotAsync()).IsEnabled(Capability.GoogleSignIn));
    }

    /// <summary>The platform's "Social sign-in" feature switch closes Google sign-in, the settings flag and linking.</summary>
    [Fact]
    public async Task Switching_the_social_login_feature_off_closes_it()
    {
        var user = await SeedUserAsync();
        await SetPlatformFeatureAsync(FeatureRegistry.Keys.SocialLogin, false);
        try
        {
            await using var anon = AsAnon();
            Assert.Equal("Feature.Disabled", (await anon.Sender.Send(new SignInWithGoogleCommand(FakeGoogleTokenValidator.Token($"sub-{Uid()}", "x@test.local"), FakeGoogleTokenValidator.TestNonce))).Error.Code);
            Assert.False((await anon.Sender.Send(new GetAppSettingsQuery())).Value!.GoogleSignIn);

            await using var link = As(user.Id, user.Email!);
            Assert.Equal("Feature.Disabled", (await link.Sender.Send(new LinkGoogleAccountCommand(FakeGoogleTokenValidator.Token($"sub-{Uid()}", user.Email), FakeGoogleTokenValidator.TestNonce))).Error.Code);
        }
        finally
        {
            await ResetFeatureSwitchesAsync();
        }
    }

    // ── linking from account settings ──────────────────────────────────────

    /// <summary>The same mailbox links with the token alone.</summary>
    [Fact]
    public async Task Linking_a_google_account_with_the_same_email_needs_no_password()
    {
        var user = await SeedUserAsync();
        var sub = $"sub-{Uid()}";

        await using var ctx = As(user.Id, user.Email!);
        var result = await ctx.Sender.Send(new LinkGoogleAccountCommand(FakeGoogleTokenValidator.Token(sub, user.Email), FakeGoogleTokenValidator.TestNonce));

        Assert.True(result.IsSuccess, result.IsSuccess ? "" : result.Error.Message);
        Assert.Equal("google", result.Value!.Provider);
        await using var db = SeedDb();
        Assert.Equal(user.Id, (await db.ExternalLogins.SingleAsync(l => l.Subject == sub)).UserId);
    }

    /// <summary>A Google account with ANOTHER email needs the account password, so a hijacked session alone cannot add a back door.</summary>
    [Fact]
    public async Task Linking_a_google_account_with_a_different_email_requires_the_password()
    {
        var user = await SeedUserAsync();
        var token = FakeGoogleTokenValidator.Token($"sub-{Uid()}", $"other-{Uid()}@test.local");

        await using var none = As(user.Id, user.Email!);
        Assert.Equal("ExternalLogin.PasswordRequired", (await none.Sender.Send(new LinkGoogleAccountCommand(token, FakeGoogleTokenValidator.TestNonce))).Error.Code);

        await using var wrong = As(user.Id, user.Email!);
        var refused = await wrong.Sender.Send(new LinkGoogleAccountCommand(token, FakeGoogleTokenValidator.TestNonce, "Wr0ng!Passw0rd#1"));
        Assert.Equal("Auth.InvalidCredentials", refused.Error.Code);

        await using var right = As(user.Id, user.Email!);
        Assert.True((await right.Sender.Send(new LinkGoogleAccountCommand(token, FakeGoogleTokenValidator.TestNonce, Password))).IsSuccess);
    }

    /// <summary>A Google-created account has no password to confirm with, so it can only link a Google account with its own email.</summary>
    [Fact]
    public async Task A_passwordless_account_can_only_link_a_google_account_with_its_own_email()
    {
        var user = await SeedUserAsync(hasPassword: false);

        await using var ctx = As(user.Id, user.Email!);
        var result = await ctx.Sender.Send(new LinkGoogleAccountCommand(FakeGoogleTokenValidator.Token($"sub-{Uid()}", $"other-{Uid()}@test.local"), FakeGoogleTokenValidator.TestNonce, Password));

        Assert.Equal("ExternalLogin.EmailMismatch", result.Error.Code);
    }

    /// <summary>One Google identity belongs to one account; one account links one Google identity.</summary>
    [Fact]
    public async Task A_google_identity_or_an_account_cannot_be_linked_twice()
    {
        var owner = await SeedUserAsync();
        var sub = $"sub-{Uid()}";
        await LinkAsync(owner.Id, sub);
        var other = await SeedUserAsync();

        await using var taken = As(other.Id, other.Email!);
        Assert.Equal("ExternalLogin.AlreadyLinked", (await taken.Sender.Send(new LinkGoogleAccountCommand(FakeGoogleTokenValidator.Token(sub, other.Email), FakeGoogleTokenValidator.TestNonce))).Error.Code);

        await using var twice = As(owner.Id, owner.Email!);
        Assert.Equal("ExternalLogin.ProviderAlreadyLinked", (await twice.Sender.Send(new LinkGoogleAccountCommand(FakeGoogleTokenValidator.Token($"sub-{Uid()}", owner.Email), FakeGoogleTokenValidator.TestNonce))).Error.Code);
    }

    /// <summary>A Google account whose email Google has not verified can never be connected.</summary>
    [Fact]
    public async Task An_unverified_google_email_cannot_be_linked()
    {
        var user = await SeedUserAsync();

        await using var ctx = As(user.Id, user.Email!);
        var result = await ctx.Sender.Send(new LinkGoogleAccountCommand(FakeGoogleTokenValidator.Token($"sub-{Uid()}", user.Email, emailVerified: false), FakeGoogleTokenValidator.TestNonce));

        Assert.Equal("Auth.ExternalEmailUnverified", result.Error.Code);
    }

    /// <summary>The platform admin links Google from settings (the path auto-linking points them to), and it then signs in.</summary>
    [Fact]
    public async Task A_platform_admin_can_link_google_while_signed_in_and_then_sign_in_with_it()
    {
        var admin = await SeedUserAsync(platformAdmin: true);
        var sub = $"sub-{Uid()}";

        await using (var link = As(admin.Id, admin.Email!))
            Assert.True((await link.Sender.Send(new LinkGoogleAccountCommand(FakeGoogleTokenValidator.Token(sub, admin.Email), FakeGoogleTokenValidator.TestNonce))).IsSuccess);

        await using var signIn = AsAnon();
        var result = await signIn.Sender.Send(new SignInWithGoogleCommand(FakeGoogleTokenValidator.Token(sub, admin.Email), FakeGoogleTokenValidator.TestNonce));
        Assert.True(result.IsSuccess);
        Assert.NotEmpty(result.Value!.AccessToken);
    }

    /// <summary>A support session acts as a role in an organisation: it can never change the real user's sign-in methods.</summary>
    [Fact]
    public async Task A_support_session_can_neither_link_nor_unlink()
    {
        var admin = await SeedUserAsync(platformAdmin: true);
        var ws = new Workspace { Id = Guid.NewGuid(), Name = $"ws-{Uid()}", Kind = WorkspaceKind.Managed };
        await using (var db = SeedDb())
        {
            db.Workspaces.Add(ws);
            await db.SaveChangesAsync();
        }

        await using var session = AsSupportSession(admin.Id, admin.Email!, ws.Id, AdminRoleId);
        var link = await session.Sender.Send(new LinkGoogleAccountCommand(FakeGoogleTokenValidator.Token($"sub-{Uid()}", admin.Email), FakeGoogleTokenValidator.TestNonce));
        var unlink = await session.Sender.Send(new UnlinkExternalLoginCommand("google"));

        Assert.Equal("Auth.SupportSessionRestricted", link.Error.Code);
        Assert.Equal("Auth.SupportSessionRestricted", unlink.Error.Code);
    }

    // ── listing and unlinking ──────────────────────────────────────────────

    /// <summary>The list says whether the user has a password and whether unlinking would leave a way in.</summary>
    [Fact]
    public async Task The_list_reports_the_password_and_whether_unlinking_is_allowed()
    {
        var withPassword = await SeedUserAsync();
        await LinkAsync(withPassword.Id, $"sub-{Uid()}");
        var googleOnly = await SeedUserAsync(hasPassword: false);
        await LinkAsync(googleOnly.Id, $"sub-{Uid()}");

        await using var a = As(withPassword.Id, withPassword.Email!);
        var listA = (await a.Sender.Send(new GetMyExternalLoginsQuery())).Value!;
        Assert.True(listA.HasPassword);
        Assert.True(listA.CanUnlink);
        Assert.Equal("google", Assert.Single(listA.Logins).Provider);

        await using var b = As(googleOnly.Id, googleOnly.Email!);
        var listB = (await b.Sender.Send(new GetMyExternalLoginsQuery())).Value!;
        Assert.False(listB.HasPassword);
        Assert.False(listB.CanUnlink);
    }

    /// <summary>A user with a password can unlink, and it works even while Google sign-in is switched off.</summary>
    [Fact]
    public async Task A_user_with_a_password_can_unlink_even_while_google_is_off()
    {
        var user = await SeedUserAsync();
        await LinkAsync(user.Id, $"sub-{Uid()}");

        await using var ctx = AsWithInactiveServices(user.Id, user.Email!);
        Assert.True((await ctx.Sender.Send(new UnlinkExternalLoginCommand("Google"))).IsSuccess);

        await using var db = SeedDb();
        Assert.False(await db.ExternalLogins.AnyAsync(l => l.UserId == user.Id));
        Assert.True(await db.ActivityLogs.AnyAsync(a => a.EntityType == "ExternalLogin" && a.Action == "Unlinked" && a.UserId == user.Id));
    }

    /// <summary>The last sign-in method cannot be removed; once a password is chosen (reset by email) it can.</summary>
    [Fact]
    public async Task The_only_sign_in_method_cannot_be_unlinked_until_a_password_is_chosen()
    {
        var email = $"only-{Uid()}@test.local";
        await using (var create = AsAnon())
            Assert.True((await create.Sender.Send(new SignInWithGoogleCommand(FakeGoogleTokenValidator.Token($"sub-{Uid()}", email), FakeGoogleTokenValidator.TestNonce))).IsSuccess);
        Guid userId;
        await using (var db = SeedDb())
            userId = (await db.Users.SingleAsync(u => u.Email == email)).Id;

        await using var blocked = As(userId, email);
        var refused = await blocked.Sender.Send(new UnlinkExternalLoginCommand("google"));
        Assert.Equal("ExternalLogin.LastSignInMethod", refused.Error.Code);
        await using (var db = SeedDb())
            Assert.True(await db.ExternalLogins.AnyAsync(l => l.UserId == userId));

        // Choose a password through "forgot password": that is what the refusal tells the user to do.
        await using var ask = AsAnon();
        Assert.True((await ask.Sender.Send(new ForgotPasswordCommand(email))).IsSuccess);
        var code = ask.Get<CapturingEmailSender>().LastTemplate!.Variables["CODE"];
        await using var reset = AsAnon();
        Assert.True((await reset.Sender.Send(new ResetPasswordWithCodeCommand(email, code, NewPassword))).IsSuccess);

        await using var ok = As(userId, email);
        Assert.True((await ok.Sender.Send(new UnlinkExternalLoginCommand("google"))).IsSuccess);
        await using var login = AsAnon();
        Assert.True((await login.Sender.Send(new LoginQuery(email, NewPassword))).IsSuccess);
    }

    /// <summary>Unknown providers and providers that are not linked are a 404, not an error.</summary>
    [Fact]
    public async Task Unlinking_something_that_is_not_linked_is_a_404()
    {
        var user = await SeedUserAsync();

        await using var ctx = As(user.Id, user.Email!);
        Assert.Equal("ExternalLogin.NotFound", (await ctx.Sender.Send(new UnlinkExternalLoginCommand("google"))).Error.Code);
        Assert.Equal("ExternalLogin.NotFound", (await ctx.Sender.Send(new UnlinkExternalLoginCommand("facebook"))).Error.Code);
    }

    /// <summary>The unique index on (provider, subject) holds at the database level, not only in the handlers.</summary>
    [Fact]
    public async Task The_database_refuses_the_same_provider_identity_twice()
    {
        var a = await SeedUserAsync();
        var b = await SeedUserAsync();
        var sub = $"sub-{Uid()}";
        await LinkAsync(a.Id, sub);

        await using var db = SeedDb();
        db.ExternalLogins.Add(new ExternalLogin { Id = Guid.NewGuid(), UserId = b.Id, Provider = "google", Subject = sub });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    // ── helpers ────────────────────────────────────────────────────────────

    private async Task LinkAsync(Guid userId, string subject)
    {
        await using var db = SeedDb();
        db.ExternalLogins.Add(new ExternalLogin
        {
            Id = Guid.NewGuid(), UserId = userId, Provider = "google", Subject = subject, Email = "linked@test.local",
            CreatedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
    }

    private async Task EnableEmailMfaAsync(Guid userId)
    {
        await using var db = SeedDb();
        await db.MfaSettings.Where(m => m.UserId == userId)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsEmailMfaEnabled, true));
    }

    private async Task<User> SeedUserAsync(
        bool verified = true, bool platformAdmin = false, bool active = true, bool assistant = false,
        bool mustChangeCredentials = false, bool hasPassword = true)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id,
            Email = $"g9-{Uid()}@test.local",
            FirstName = "G9",
            LastName = "User",
            PasswordHash = Hasher.HashPassword(Password),
            HasLocalPassword = hasPassword,
            IsPlatformAdmin = platformAdmin,
            IsAssistant = assistant,
            IsActive = active,
            EmailVerified = verified,
            MustChangeCredentials = mustChangeCredentials,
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
