using Microsoft.EntityFrameworkCore;
using OtpNet;
using Core.Application.Features.Account.Commands.ConfirmMfa;
using Core.Application.Features.Account.Commands.EnableMfa;
using Core.Application.Features.Account.Commands.UpdateMySecurity;
using Core.Application.Features.Auth.Commands.Register;
using Core.Application.Features.Auth.Queries.Login;
using Core.Application.Features.Settings.Commands.UpdateAppSettings;
using Core.Application.Features.Settings.Queries.GetAppSettings;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Tests for the app-wide <see cref="AppSettings"/> singleton (Plan.md, Resolved Decisions Log, item 18) — the platform-admin-
/// editable toggles that let email verification and MFA stand down entirely, app-wide, without
/// a redeploy.
///
/// IMPORTANT: <c>AppSettings</c> is a single global row shared by every test in this collection
/// (tests run sequentially within <c>[Collection("Integration")]</c>, but still share one
/// database). The seeded default is <c>false</c>/<c>true</c> — email verification off because the
/// starter ships no real email sender or verification screens; MFA on because TOTP needs no
/// external provider. Any test that changes a toggle away from that default MUST restore it in
/// a <c>finally</c> block, or it will silently change the behavior of every unrelated test —
/// including in other files — that runs afterward.
/// </summary>
[Collection("Integration")]
public sealed class AppSettingsTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    [Fact]
    public async Task UpdateAppSettings_non_superadmin_returns_forbidden()
    {
        var email = $"as-{Uid()}@test.local";
        await using var regCtx = AsAnon();
        var reg = await regCtx.Sender.Send(new RegisterCommand(email, "P@ssw0rd1234!", "Regular User", null));
        Assert.True(reg.IsSuccess);

        await using var ctx = As(reg.Value!, email);
        var result = await ctx.Sender.Send(new UpdateAppSettingsCommand(RequireEmailVerification: false, MfaFeatureEnabled: false));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.Forbidden", result.Error.Code);
    }

    [Fact]
    public async Task UpdateAppSettings_superadmin_succeeds_and_get_reflects_the_change()
    {
        var superAdmin = await SeedSuperAdminAsync();

        await using var ctx = As(superAdmin.Id, superAdmin.Email);
        try
        {
            var update = await ctx.Sender.Send(new UpdateAppSettingsCommand(RequireEmailVerification: false, MfaFeatureEnabled: false));
            Assert.True(update.IsSuccess, update.Error?.Message);
            Assert.False(update.Value!.RequireEmailVerification);
            Assert.False(update.Value.MfaFeatureEnabled);

            var read = await ctx.Sender.Send(new GetAppSettingsQuery());
            Assert.True(read.IsSuccess);
            Assert.False(read.Value!.RequireEmailVerification);
            Assert.False(read.Value.MfaFeatureEnabled);
        }
        finally
        {
            await ResetAppSettingsToDefaultAsync();
        }
    }

    [Fact]
    public async Task Fresh_database_seeds_the_gate_off_so_an_unverified_user_can_enable_totp_mfa()
    {
        // Proves the shipped default itself: RequireEmailVerification seeded false — no setup,
        // no flag changes. An unverified user can complete the gated TOTP enrolment flow.
        await using var db = SeedDb();
        var settings = await db.AppSettings.SingleAsync(x => x.Id == AppSettings.SingletonId);
        Assert.False(settings.RequireEmailVerification);

        var email = $"as-{Uid()}@test.local";
        await using var regCtx = AsAnon();
        var reg = await regCtx.Sender.Send(new RegisterCommand(email, "P@ssw0rd1234!", "Unverified MFA User", null));
        Assert.True(reg.IsSuccess);

        await using var enableCtx = As(reg.Value!, email);
        var enable = await enableCtx.Sender.Send(new EnableMfaCommand(MfaChannel.Totp));
        Assert.True(enable.IsSuccess, enable.Error?.Message);

        await using var confirmCtx = As(reg.Value!, email);
        var confirm = await confirmCtx.Sender.Send(new ConfirmMfaCommand(MfaChannel.Totp, GenerateTotpCode(enable.Value!.Secret!)));
        Assert.True(confirm.IsSuccess, confirm.Error?.Message);

        Assert.True(db.Users.Include(u => u.Mfa).Single(u => u.Id == reg.Value).Mfa.IsTotpMfaEnabled);
    }

    [Fact]
    public async Task Email_verification_gate_blocks_an_unverified_caller_when_enabled()
    {
        // The seeded default keeps the gate OFF, so turn it on explicitly to prove the gate
        // itself still works once a project enables it: a brand new, unverified user is blocked
        // from a security-sensitive command.
        await SetAppSettingsAsync(requireEmailVerification: true, mfaFeatureEnabled: true);
        try
        {
            var email = $"as-{Uid()}@test.local";
            await using var regCtx = AsAnon();
            var reg = await regCtx.Sender.Send(new RegisterCommand(email, "P@ssw0rd1234!", "Unverified User", null));
            Assert.True(reg.IsSuccess);

            await using var ctx = As(reg.Value!, email);
            var result = await ctx.Sender.Send(new UpdateMySecurityCommand("P@ssw0rd1234!", "NewP@ssw0rd2!", "NewP@ssw0rd2!"));

            Assert.False(result.IsSuccess);
            Assert.Equal("Auth.EmailNotVerified", result.Error.Code);
        }
        finally
        {
            await ResetAppSettingsToDefaultAsync();
        }
    }

    [Fact]
    public async Task Email_verification_gate_stands_down_once_disabled_appwide()
    {
        await SetAppSettingsAsync(requireEmailVerification: false, mfaFeatureEnabled: true);
        try
        {
            var email = $"as-{Uid()}@test.local";
            await using var regCtx = AsAnon();
            var reg = await regCtx.Sender.Send(new RegisterCommand(email, "P@ssw0rd1234!", "Unverified User", null));
            Assert.True(reg.IsSuccess);

            await using var ctx = As(reg.Value!, email);
            var result = await ctx.Sender.Send(new UpdateMySecurityCommand("P@ssw0rd1234!", "NewP@ssw0rd2!", "NewP@ssw0rd2!"));

            Assert.True(result.IsSuccess, result.Error?.Message);
        }
        finally
        {
            await ResetAppSettingsToDefaultAsync();
        }
    }

    [Fact]
    public async Task EnableMfa_is_rejected_while_the_feature_is_disabled_appwide()
    {
        // Also turn RequireEmailVerification off — otherwise a freshly-registered, unverified
        // user would be rejected by that gate first and never reach the check under test here.
        await SetAppSettingsAsync(requireEmailVerification: false, mfaFeatureEnabled: false);
        try
        {
            var email = $"as-{Uid()}@test.local";
            await using var regCtx = AsAnon();
            var reg = await regCtx.Sender.Send(new RegisterCommand(email, "P@ssw0rd1234!", "MFA Hopeful", null));
            Assert.True(reg.IsSuccess);

            await using var ctx = As(reg.Value!, email);
            var result = await ctx.Sender.Send(new EnableMfaCommand(MfaChannel.Totp));

            Assert.False(result.IsSuccess);
            Assert.Equal("Mfa.FeatureDisabled", result.Error.Code);
        }
        finally
        {
            await ResetAppSettingsToDefaultAsync();
        }
    }

    [Fact]
    public async Task Login_skips_the_mfa_challenge_once_disabled_appwide_even_for_a_user_who_previously_enabled_totp()
    {
        var email = $"as-{Uid()}@test.local";
        const string password = "P@ssw0rd1234!";

        try
        {
            // Enroll TOTP first. Registering doesn't need any flag setup — the gate is seeded
            // off, and MfaFeatureEnabled is seeded on.
            await using var regCtx = AsAnon();
            var reg = await regCtx.Sender.Send(new RegisterCommand(email, password, "Formerly MFA User", null));
            Assert.True(reg.IsSuccess);
            var userId = reg.Value!;

            // Pin both flags explicitly for the enroll step — the test must not silently
            // depend on whatever the seeded defaults happen to be.
            await SetAppSettingsAsync(requireEmailVerification: false, mfaFeatureEnabled: true);

            await using var enrollCtx = As(userId, email);
            var enable = await enrollCtx.Sender.Send(new EnableMfaCommand(MfaChannel.Totp));
            Assert.True(enable.IsSuccess, enable.Error?.Message);

            var code = GenerateTotpCode(enable.Value!.Secret!);
            var confirm = await enrollCtx.Sender.Send(new ConfirmMfaCommand(MfaChannel.Totp, code));
            Assert.True(confirm.IsSuccess, confirm.Error?.Message);

            // Now turn MFA OFF app-wide for the actual scenario under test — login must ignore
            // this user's IsTotpMfaEnabled=true while the app-wide switch is off.
            await SetAppSettingsAsync(requireEmailVerification: false, mfaFeatureEnabled: false);

            await using var loginCtx = AsAnon();
            var login = await loginCtx.Sender.Send(new LoginQuery(email, password));

            Assert.True(login.IsSuccess, login.Error?.Message);
            Assert.False(login.Value!.RequiresMfa);
            Assert.NotEmpty(login.Value.AccessToken);
        }
        finally
        {
            await ResetAppSettingsToDefaultAsync();
        }
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private async Task<User> SeedSuperAdminAsync()
    {
        var superAdminId = Guid.NewGuid();
        var superAdmin = new User
        {
            Id = superAdminId, Email = $"sa-{Uid()}@test.local", FirstName = "SA",
            PasswordHash = "x", IsPlatformAdmin = true, IsActive = true,
            Mfa = new MfaSettings { UserId = superAdminId },
            Notifications = new NotificationSettings { UserId = superAdminId },
        };

        await using var db = SeedDb();
        db.Users.Add(superAdmin);
        await db.SaveChangesAsync();

        return superAdmin;
    }

    private async Task SetAppSettingsAsync(bool requireEmailVerification, bool mfaFeatureEnabled)
    {
        await using var db = SeedDb();
        var settings = await db.AppSettings.SingleAsync(x => x.Id == AppSettings.SingletonId);
        settings.RequireEmailVerification = requireEmailVerification;
        settings.MfaFeatureEnabled = mfaFeatureEnabled;
        await db.SaveChangesAsync();
    }

    /// <summary>Restores the seeded default (false/true) — call from every test's <c>finally</c>
    /// that changes either toggle, so it never leaks into an unrelated test run afterward.</summary>
    private Task ResetAppSettingsToDefaultAsync() => SetAppSettingsAsync(requireEmailVerification: false, mfaFeatureEnabled: true);

    private static string GenerateTotpCode(string secretBase32) =>
        new Totp(Base32Encoding.ToBytes(secretBase32)).ComputeTotp();
}
