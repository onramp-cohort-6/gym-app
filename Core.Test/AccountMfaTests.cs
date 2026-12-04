using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using OtpNet;
using Core.Application.Common.Interfaces;
using Core.Application.Features.Account.Commands.ConfirmMfa;
using Core.Application.Features.Account.Commands.DisableMfa;
using Core.Application.Features.Account.Commands.EnableMfa;
using Core.Application.Features.Account.Commands.RegenerateRecoveryCodes;
using Core.Application.Features.Account.Queries.GetMyMfaStatus;
using Core.Application.Features.Auth.Commands.SendMfaCode;
using Core.Application.Features.Auth.Commands.VerifyMfa;
using Core.Application.Features.Auth.Queries.Login;
using Core.Domain.Identity;
using Core.Infrastructure.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Integration tests for the multi-channel MFA engine: TOTP (regression-checked against the
/// original single-channel implementation), Email/SMS/WhatsApp/Push enable-confirm-verify
/// flows, disable, recovery codes, and the security properties (distinct-audience challenge
/// token, live-DB re-check instead of trusting the challenge token's channel claims).
/// </summary>
[Collection("Integration")]
public sealed class AccountMfaTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private const string KnownPassword = "Str0ng!Passw0rd#1";

    // ── TOTP (regression) ───────────────────────────────────────────────────

    [Fact]
    public async Task Totp_enable_then_confirm_with_valid_code_succeeds_and_returns_recovery_codes()
    {
        var user = await SeedVerifiedUserAsync();

        await using var ctx1 = As(user.Id, user.Email);
        var enable = await ctx1.Sender.Send(new EnableMfaCommand(MfaChannel.Totp));
        Assert.True(enable.IsSuccess);
        Assert.True(enable.Value!.RequiresConfirmation);
        Assert.NotEmpty(enable.Value.Secret!);
        Assert.Contains("otpauth://totp/", enable.Value.ProvisioningUri);

        await using var ctx2 = As(user.Id, user.Email);
        var confirm = await ctx2.Sender.Send(new ConfirmMfaCommand(MfaChannel.Totp, GenerateTotpCode(enable.Value.Secret!)));

        Assert.True(confirm.IsSuccess, $"Expected success but got: {confirm.Error.Message}");
        Assert.Equal(8, confirm.Value!.RecoveryCodes.Count);
        Assert.Equal(8, confirm.Value.RecoveryCodes.Distinct().Count());

        await using var db = SeedDb();
        var stored = db.Users.Include(u => u.Mfa).Single(u => u.Id == user.Id);
        Assert.True(stored.Mfa.IsTotpMfaEnabled);
        Assert.NotNull(stored.Mfa.TotpEnabledAt);
    }

    [Fact]
    public async Task Totp_confirm_with_wrong_code_fails_and_leaves_totp_disabled()
    {
        var user = await SeedVerifiedUserAsync();

        await using var ctx1 = As(user.Id, user.Email);
        await ctx1.Sender.Send(new EnableMfaCommand(MfaChannel.Totp));

        await using var ctx2 = As(user.Id, user.Email);
        var confirm = await ctx2.Sender.Send(new ConfirmMfaCommand(MfaChannel.Totp, "000000"));

        Assert.False(confirm.IsSuccess);
        Assert.Equal("Mfa.InvalidCode", confirm.Error.Code);

        await using var db = SeedDb();
        Assert.False(db.Users.Include(u => u.Mfa).Single(u => u.Id == user.Id).Mfa.IsTotpMfaEnabled);
    }

    [Fact]
    public async Task Login_with_totp_enabled_returns_mfa_challenge_listing_totp_as_available()
    {
        var (user, _) = await SeedUserWithTotpEnabledAsync();

        await using var ctx = AsAnon();
        var login = await ctx.Sender.Send(new LoginQuery(user.Email, KnownPassword));

        Assert.True(login.IsSuccess);
        Assert.True(login.Value!.RequiresMfa);
        Assert.False(string.IsNullOrEmpty(login.Value.MfaChallengeToken));
        Assert.Contains(MfaChannel.Totp, login.Value.AvailableChannels!);
        Assert.Empty(login.Value.AccessToken);
        Assert.Empty(login.Value.RefreshToken);
    }

    [Fact]
    public async Task VerifyMfa_totp_with_valid_code_completes_login()
    {
        var (user, secret) = await SeedUserWithTotpEnabledAsync();

        await using var ctx1 = AsAnon();
        var login = await ctx1.Sender.Send(new LoginQuery(user.Email, KnownPassword));

        await using var ctx2 = AsAnon();
        var verify = await ctx2.Sender.Send(new VerifyMfaCommand(login.Value!.MfaChallengeToken, GenerateTotpCode(secret), MfaChannel.Totp));

        Assert.True(verify.IsSuccess, $"Expected success but got: {verify.Error.Message}");
        Assert.NotEmpty(verify.Value!.AccessToken);
        Assert.NotEmpty(verify.Value.RefreshToken);
    }

    [Fact]
    public async Task VerifyMfa_totp_with_wrong_code_fails()
    {
        var (user, _) = await SeedUserWithTotpEnabledAsync();

        await using var ctx1 = AsAnon();
        var login = await ctx1.Sender.Send(new LoginQuery(user.Email, KnownPassword));

        await using var ctx2 = AsAnon();
        var verify = await ctx2.Sender.Send(new VerifyMfaCommand(login.Value!.MfaChallengeToken, "000000", MfaChannel.Totp));

        Assert.False(verify.IsSuccess);
        Assert.Equal("Auth.InvalidMfaCode", verify.Error.Code);
    }

    [Fact]
    public async Task VerifyMfa_with_garbage_challenge_token_fails()
    {
        await using var ctx = AsAnon();
        var verify = await ctx.Sender.Send(new VerifyMfaCommand("not-a-real-token", "123456", MfaChannel.Totp));

        Assert.False(verify.IsSuccess);
        Assert.Equal("Auth.InvalidMfaChallenge", verify.Error.Code);
    }

    [Fact]
    public async Task VerifyMfa_accepts_a_recovery_code_exactly_once()
    {
        var user = await SeedVerifiedUserAsync();

        await using var ctx1 = As(user.Id, user.Email);
        var enable = await ctx1.Sender.Send(new EnableMfaCommand(MfaChannel.Totp));

        await using var ctx2 = As(user.Id, user.Email);
        var confirm = await ctx2.Sender.Send(new ConfirmMfaCommand(MfaChannel.Totp, GenerateTotpCode(enable.Value!.Secret!)));
        var recoveryCode = confirm.Value!.RecoveryCodes[0];

        await using var ctx3 = AsAnon();
        var login1 = await ctx3.Sender.Send(new LoginQuery(user.Email, KnownPassword));

        await using var ctx4 = AsAnon();
        var firstUse = await ctx4.Sender.Send(new VerifyMfaCommand(login1.Value!.MfaChallengeToken, recoveryCode, MfaChannel.Totp));
        Assert.True(firstUse.IsSuccess, $"Expected success but got: {firstUse.Error.Message}");

        await using var ctx5 = AsAnon();
        var login2 = await ctx5.Sender.Send(new LoginQuery(user.Email, KnownPassword));

        await using var ctx6 = AsAnon();
        var secondUse = await ctx6.Sender.Send(new VerifyMfaCommand(login2.Value!.MfaChallengeToken, recoveryCode, MfaChannel.Totp));
        Assert.False(secondUse.IsSuccess);
        Assert.Equal("Auth.InvalidMfaCode", secondUse.Error.Code);
    }

    [Fact]
    public async Task MfaChallengeToken_uses_a_distinct_audience_from_normal_access_tokens()
    {
        var (user, _) = await SeedUserWithTotpEnabledAsync();

        await using var ctx = AsAnon();
        var login = await ctx.Sender.Send(new LoginQuery(user.Email, KnownPassword));
        Assert.True(login.Value!.RequiresMfa);

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(login.Value.MfaChallengeToken);

        Assert.Contains("mfa-challenge", jwt.Audiences);
        Assert.DoesNotContain("core-test", jwt.Audiences);
    }

    // ── Email channel ────────────────────────────────────────────────────────

    [Fact]
    public async Task EnableMfa_email_requires_verified_email()
    {
        // The gate is seeded OFF app-wide — opt in explicitly, restore in finally.
        await SetRequireEmailVerificationAsync(true);
        try
        {
            var user = await SeedUnverifiedUserAsync();

            await using var ctx = As(user.Id, user.Email);
            var result = await ctx.Sender.Send(new EnableMfaCommand(MfaChannel.Email));

            Assert.False(result.IsSuccess);
            Assert.Equal("Auth.EmailNotVerified", result.Error.Code);
        }
        finally
        {
            await SetRequireEmailVerificationAsync(false);
        }
    }

    [Fact]
    public async Task EnableMfa_email_activates_immediately_for_a_verified_user()
    {
        var user = await SeedVerifiedUserAsync();

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new EnableMfaCommand(MfaChannel.Email));

        Assert.True(result.IsSuccess);
        Assert.False(result.Value!.RequiresConfirmation);

        await using var db = SeedDb();
        Assert.True(db.Users.Include(u => u.Mfa).Single(u => u.Id == user.Id).Mfa.IsEmailMfaEnabled);
    }

    [Fact]
    public async Task SendMfaCode_and_VerifyMfa_succeed_for_the_email_channel()
    {
        var (user, sessionCtx) = await SeedUserWithEmailMfaEnabledAsync();

        await using var loginCtx = AsAnon();
        var login = await loginCtx.Sender.Send(new LoginQuery(user.Email, KnownPassword));
        Assert.True(login.Value!.RequiresMfa);
        Assert.Contains(MfaChannel.Email, login.Value.AvailableChannels!);

        await using var sendCtx = AsAnon();
        var capturingEmail = sendCtx.Get<CapturingEmailSender>();
        var send = await sendCtx.Sender.Send(new SendMfaCodeCommand(login.Value.MfaChallengeToken, MfaChannel.Email));
        Assert.True(send.IsSuccess, $"Expected success but got: {send.Error.Message}");
        Assert.Equal(user.Email, capturingEmail.LastToEmail);

        var code = ExtractCode(capturingEmail.LastBody!);

        await using var verifyCtx = AsAnon();
        var verify = await verifyCtx.Sender.Send(new VerifyMfaCommand(login.Value.MfaChallengeToken, code, MfaChannel.Email));
        Assert.True(verify.IsSuccess, $"Expected success but got: {verify.Error.Message}");
        Assert.NotEmpty(verify.Value!.AccessToken);
    }

    // ── SMS / WhatsApp channels ──────────────────────────────────────────────

    [Fact]
    public async Task EnableMfa_sms_requires_a_phone_number_on_file()
    {
        var user = await SeedVerifiedUserAsync();

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new EnableMfaCommand(MfaChannel.Sms));

        Assert.False(result.IsSuccess);
        Assert.Equal("Mfa.PhoneNumberRequired", result.Error.Code);
    }

    [Fact]
    public async Task EnableMfa_sms_sends_a_code_and_confirm_activates_the_channel()
    {
        var user = await SeedVerifiedUserAsync(phoneNumber: "+15550001111");

        await using var ctx1 = As(user.Id, user.Email);
        var capturingSms = ctx1.Get<CapturingSmsSender>();
        var enable = await ctx1.Sender.Send(new EnableMfaCommand(MfaChannel.Sms));
        Assert.True(enable.IsSuccess, $"Expected success but got: {enable.Error.Message}");
        Assert.True(enable.Value!.RequiresConfirmation);
        Assert.Equal(user.PhoneNumbers.First().Number, capturingSms.LastToPhoneNumber);

        var code = ExtractCode(capturingSms.LastMessage!);

        await using var ctx2 = As(user.Id, user.Email);
        var confirm = await ctx2.Sender.Send(new ConfirmMfaCommand(MfaChannel.Sms, code));
        Assert.True(confirm.IsSuccess, $"Expected success but got: {confirm.Error.Message}");

        await using var db = SeedDb();
        Assert.True(db.Users.Include(u => u.Mfa).Single(u => u.Id == user.Id).Mfa.IsSmsMfaEnabled);
    }

    [Fact]
    public async Task EnableMfa_whatsapp_sends_a_code_and_confirm_activates_the_channel()
    {
        var user = await SeedVerifiedUserAsync(phoneNumber: "+15550002222");

        await using var ctx1 = As(user.Id, user.Email);
        var capturingWhatsApp = ctx1.Get<CapturingWhatsAppSender>();
        var enable = await ctx1.Sender.Send(new EnableMfaCommand(MfaChannel.WhatsApp));
        Assert.True(enable.IsSuccess, $"Expected success but got: {enable.Error.Message}");

        var code = ExtractCode(capturingWhatsApp.LastMessage!);

        await using var ctx2 = As(user.Id, user.Email);
        var confirm = await ctx2.Sender.Send(new ConfirmMfaCommand(MfaChannel.WhatsApp, code));
        Assert.True(confirm.IsSuccess, $"Expected success but got: {confirm.Error.Message}");

        await using var db = SeedDb();
        Assert.True(db.Users.Include(u => u.Mfa).Single(u => u.Id == user.Id).Mfa.IsWhatsAppMfaEnabled);
    }

    // ── Push channel ─────────────────────────────────────────────────────────

    [Fact]
    public async Task EnableMfa_push_requires_a_device_token_on_file()
    {
        var user = await SeedVerifiedUserAsync();

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new EnableMfaCommand(MfaChannel.PushNotification));

        Assert.False(result.IsSuccess);
        Assert.Equal("Mfa.DeviceTokenRequired", result.Error.Code);
    }

    [Fact]
    public async Task EnableMfa_push_activates_immediately_once_a_device_token_exists()
    {
        var user = await SeedVerifiedUserAsync();
        await using (var db = SeedDb())
        {
            db.Users.Include(u => u.Mfa).Single(u => u.Id == user.Id).Mfa.DevicePushToken = "device-token-abc";
            await db.SaveChangesAsync();
        }

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new EnableMfaCommand(MfaChannel.PushNotification));

        Assert.True(result.IsSuccess);
        Assert.False(result.Value!.RequiresConfirmation);
    }

    // ── Cross-channel guards ─────────────────────────────────────────────────

    [Fact]
    public async Task SendMfaCode_rejects_totp_since_it_is_never_dispatched()
    {
        var (user, _) = await SeedUserWithTotpEnabledAsync();

        await using var loginCtx = AsAnon();
        var login = await loginCtx.Sender.Send(new LoginQuery(user.Email, KnownPassword));

        await using var ctx = AsAnon();
        var send = await ctx.Sender.Send(new SendMfaCodeCommand(login.Value!.MfaChallengeToken, MfaChannel.Totp));

        Assert.False(send.IsSuccess);
        Assert.Equal("Mfa.TotpNotDispatchable", send.Error.Code);
    }

    [Fact]
    public async Task SendMfaCode_rejects_a_channel_the_user_has_not_enabled()
    {
        var (user, _) = await SeedUserWithTotpEnabledAsync();

        await using var loginCtx = AsAnon();
        var login = await loginCtx.Sender.Send(new LoginQuery(user.Email, KnownPassword));

        await using var ctx = AsAnon();
        var send = await ctx.Sender.Send(new SendMfaCodeCommand(login.Value!.MfaChallengeToken, MfaChannel.Sms));

        Assert.False(send.IsSuccess);
        Assert.Equal("Mfa.ChannelNotEnabled", send.Error.Code);
    }

    [Fact]
    public async Task Disabling_a_channel_after_challenge_issuance_invalidates_it_for_send_code_even_though_the_stale_claim_still_lists_it()
    {
        // Proves the challenge token's available_channels claim is never trusted server-side:
        // the channel is live-disabled *after* the challenge is issued, so the claim baked into
        // the still-unexpired token is now stale, but send-code must still reject it.
        var user = await SeedVerifiedUserAsync(phoneNumber: "+15550003333");

        await using (var enableCtx = As(user.Id, user.Email))
        {
            var enable = await enableCtx.Sender.Send(new EnableMfaCommand(MfaChannel.Sms));
            var code = ExtractCode(enableCtx.Get<CapturingSmsSender>().LastMessage!);
            await using var confirmCtx = As(user.Id, user.Email);
            await confirmCtx.Sender.Send(new ConfirmMfaCommand(MfaChannel.Sms, code));
        }

        await using var loginCtx = AsAnon();
        var login = await loginCtx.Sender.Send(new LoginQuery(user.Email, KnownPassword));
        Assert.Contains(MfaChannel.Sms, login.Value!.AvailableChannels!); // claim still lists it

        // Disable Sms MFA directly at the DB level, simulating it being turned off elsewhere
        // in the window between challenge issuance and this call.
        await using (var db = SeedDb())
        {
            db.Users.Include(u => u.Mfa).Single(u => u.Id == user.Id).Mfa.IsSmsMfaEnabled = false;
            await db.SaveChangesAsync();
        }

        await using var sendCtx = AsAnon();
        var send = await sendCtx.Sender.Send(new SendMfaCodeCommand(login.Value.MfaChallengeToken, MfaChannel.Sms));

        Assert.False(send.IsSuccess);
        Assert.Equal("Mfa.ChannelNotEnabled", send.Error.Code);
    }

    // ── Disable ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task DisableMfa_without_reauth_is_rejected_by_validation()
    {
        var (user, _) = await SeedUserWithTotpEnabledAsync();

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new DisableMfaCommand(MfaChannel.Totp, null, null));

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public async Task DisableMfa_with_correct_password_succeeds_and_revokes_all_sessions()
    {
        var (user, _) = await SeedUserWithTotpEnabledAsync();

        var plainToken = $"tok-{Uid()}";
        await using (var seedDb = SeedDb())
        {
            seedDb.RefreshTokens.Add(new RefreshToken
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                SessionId = Guid.NewGuid(),
                TokenHash = Sha256(plainToken),
                ExpiresAt = DateTimeOffset.UtcNow.AddDays(30),
                CreatedAt = DateTimeOffset.UtcNow,
                CreatedBy = "system"
            });
            await seedDb.SaveChangesAsync();
        }

        await using var ctx = As(user.Id, user.Email);
        var disable = await ctx.Sender.Send(new DisableMfaCommand(MfaChannel.Totp, KnownPassword, null));
        Assert.True(disable.IsSuccess, $"Expected success but got: {disable.Error.Message}");

        await using var db = SeedDb();
        var stored = db.Users.Include(u => u.Mfa).Single(u => u.Id == user.Id);
        Assert.False(stored.Mfa.IsTotpMfaEnabled);
        Assert.Null(stored.Mfa.TotpSecretEncrypted);

        var session = db.RefreshTokens.Single(t => t.UserId == user.Id);
        Assert.NotNull(session.RevokedAt);
    }

    [Fact]
    public async Task DisableMfa_for_an_already_disabled_channel_is_a_no_op_success()
    {
        var user = await SeedVerifiedUserAsync();

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new DisableMfaCommand(MfaChannel.Totp, KnownPassword, null));

        Assert.True(result.IsSuccess);
    }

    // ── Recovery codes ───────────────────────────────────────────────────────

    [Fact]
    public async Task RegenerateRecoveryCodes_requires_at_least_one_channel_enabled()
    {
        var user = await SeedVerifiedUserAsync();

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new RegenerateRecoveryCodesCommand(KnownPassword, null));

        Assert.False(result.IsSuccess);
        Assert.Equal("Mfa.NotEnabled", result.Error.Code);
    }

    [Fact]
    public async Task RegenerateRecoveryCodes_invalidates_the_previous_set()
    {
        var user = await SeedVerifiedUserAsync();

        await using var enableCtx = As(user.Id, user.Email);
        var enable = await enableCtx.Sender.Send(new EnableMfaCommand(MfaChannel.Totp));
        await using var confirmCtx = As(user.Id, user.Email);
        var confirm = await confirmCtx.Sender.Send(new ConfirmMfaCommand(MfaChannel.Totp, GenerateTotpCode(enable.Value!.Secret!)));
        var oldCode = confirm.Value!.RecoveryCodes[0];

        await using var regenCtx = As(user.Id, user.Email);
        var regenerate = await regenCtx.Sender.Send(new RegenerateRecoveryCodesCommand(KnownPassword, null));
        Assert.True(regenerate.IsSuccess, $"Expected success but got: {regenerate.Error.Message}");
        Assert.Equal(8, regenerate.Value!.RecoveryCodes.Count);
        Assert.DoesNotContain(oldCode, regenerate.Value.RecoveryCodes);

        // The old code must no longer work at login
        await using var loginCtx = AsAnon();
        var login = await loginCtx.Sender.Send(new LoginQuery(user.Email, KnownPassword));
        await using var verifyCtx = AsAnon();
        var verify = await verifyCtx.Sender.Send(new VerifyMfaCommand(login.Value!.MfaChallengeToken, oldCode, MfaChannel.Totp));
        Assert.False(verify.IsSuccess);
    }

    // ── Phase 8 rollout: recovery codes on every channel, status read ────────

    /// <summary>
    /// Email switches on without a confirm step, so it must hand out the recovery codes itself the
    /// first time; a second immediately-active channel must not issue (or invalidate) another set.
    /// </summary>
    [Fact]
    public async Task EnableMfa_email_as_first_channel_returns_recovery_codes_and_a_second_channel_does_not()
    {
        var user = await SeedVerifiedUserAsync();
        await using (var db = SeedDb())
        {
            db.Users.Include(u => u.Mfa).Single(u => u.Id == user.Id).Mfa.DevicePushToken = "device-token-p8";
            await db.SaveChangesAsync();
        }

        await using var ctx1 = As(user.Id, user.Email);
        var email = await ctx1.Sender.Send(new EnableMfaCommand(MfaChannel.Email));
        Assert.True(email.IsSuccess, $"Expected success but got: {email.Error.Message}");
        Assert.Equal(8, email.Value!.RecoveryCodes!.Count);

        await using var ctx2 = As(user.Id, user.Email);
        var push = await ctx2.Sender.Send(new EnableMfaCommand(MfaChannel.PushNotification));
        Assert.True(push.IsSuccess);
        Assert.Null(push.Value!.RecoveryCodes);

        await using var db2 = SeedDb();
        Assert.Equal(8, db2.RecoveryCodes.Count(c => c.UserId == user.Id && c.UsedAt == null));
        Assert.Contains(db2.ActivityLogs, a => a.EntityId == user.Id && a.Action == "MfaChannelEnabled");
    }

    /// <summary>
    /// A user whose only channel is Email must still be able to sign in with a recovery code when
    /// the email cannot be delivered: the Totp entry accepts it although TOTP itself is not enabled,
    /// and it is single-use.
    /// </summary>
    [Fact]
    public async Task VerifyMfa_recovery_code_signs_in_an_email_only_user_through_the_totp_entry_exactly_once()
    {
        var user = await SeedVerifiedUserAsync();
        await using var enableCtx = As(user.Id, user.Email);
        var enable = await enableCtx.Sender.Send(new EnableMfaCommand(MfaChannel.Email));
        var recoveryCode = enable.Value!.RecoveryCodes![0];

        await using var loginCtx = AsAnon();
        var login = await loginCtx.Sender.Send(new LoginQuery(user.Email, KnownPassword));
        Assert.True(login.Value!.RequiresMfa);

        await using var verifyCtx = AsAnon();
        var verify = await verifyCtx.Sender.Send(new VerifyMfaCommand(login.Value.MfaChallengeToken, recoveryCode, MfaChannel.Totp));
        Assert.True(verify.IsSuccess, $"Expected success but got: {verify.Error.Message}");

        await using var login2Ctx = AsAnon();
        var login2 = await login2Ctx.Sender.Send(new LoginQuery(user.Email, KnownPassword));
        await using var again = AsAnon();
        var second = await again.Sender.Send(new VerifyMfaCommand(login2.Value!.MfaChallengeToken, recoveryCode, MfaChannel.Totp));
        Assert.False(second.IsSuccess);
        Assert.Equal("Auth.InvalidMfaCode", second.Error.Code);
    }

    /// <summary>A recovery code is also accepted when the user picked the Email channel at the challenge.</summary>
    [Fact]
    public async Task VerifyMfa_recovery_code_is_accepted_on_the_email_channel_as_a_fallback()
    {
        var user = await SeedVerifiedUserAsync();
        await using var enableCtx = As(user.Id, user.Email);
        var enable = await enableCtx.Sender.Send(new EnableMfaCommand(MfaChannel.Email));

        await using var loginCtx = AsAnon();
        var login = await loginCtx.Sender.Send(new LoginQuery(user.Email, KnownPassword));

        await using var verifyCtx = AsAnon();
        var verify = await verifyCtx.Sender.Send(new VerifyMfaCommand(login.Value!.MfaChallengeToken, enable.Value!.RecoveryCodes![0], MfaChannel.Email));
        Assert.True(verify.IsSuccess, $"Expected success but got: {verify.Error.Message}");
    }

    /// <summary>
    /// Disabling TOTP while Email stays on must keep the recovery codes (they are the user's
    /// fallback for the remaining channel); disabling the last channel removes them.
    /// </summary>
    [Fact]
    public async Task DisableMfa_keeps_recovery_codes_while_another_channel_is_on_and_removes_them_with_the_last()
    {
        var user = await SeedVerifiedUserAsync();
        await using var e1 = As(user.Id, user.Email);
        var enableTotp = await e1.Sender.Send(new EnableMfaCommand(MfaChannel.Totp));
        await using var c1 = As(user.Id, user.Email);
        await c1.Sender.Send(new ConfirmMfaCommand(MfaChannel.Totp, GenerateTotpCode(enableTotp.Value!.Secret!)));
        await using var e2 = As(user.Id, user.Email);
        var enableEmail = await e2.Sender.Send(new EnableMfaCommand(MfaChannel.Email));
        Assert.Null(enableEmail.Value!.RecoveryCodes);

        await using var d1 = As(user.Id, user.Email);
        Assert.True((await d1.Sender.Send(new DisableMfaCommand(MfaChannel.Totp, KnownPassword, null))).IsSuccess);
        await using (var db = SeedDb())
            Assert.Equal(8, db.RecoveryCodes.Count(c => c.UserId == user.Id));

        await using var d2 = As(user.Id, user.Email);
        Assert.True((await d2.Sender.Send(new DisableMfaCommand(MfaChannel.Email, KnownPassword, null))).IsSuccess);
        await using (var db = SeedDb())
            Assert.Equal(0, db.RecoveryCodes.Count(c => c.UserId == user.Id));
    }

    /// <summary>A recovery-code guess against an account with no MFA at all is refused as an invalid challenge path, not a bypass.</summary>
    [Fact]
    public async Task VerifyMfa_via_totp_entry_is_refused_for_a_user_with_no_channel_enabled()
    {
        var user = await SeedVerifiedUserAsync();
        await using var ctx = AsAnon();
        var token = ctx.Get<IMfaChallengeTokenService>().GenerateChallengeToken(user.Id, [MfaChannel.Totp], MfaChannel.Totp);

        await using var verifyCtx = AsAnon();
        var verify = await verifyCtx.Sender.Send(new VerifyMfaCommand(token, "ABCDEF1234", MfaChannel.Totp));
        Assert.False(verify.IsSuccess);
        Assert.Equal("Auth.InvalidMfaChallenge", verify.Error.Code);
    }

    /// <summary>The status read reports the caller's own switches, recovery codes left and what can be enabled.</summary>
    [Fact]
    public async Task GetMyMfaStatus_reports_enabled_channels_and_remaining_recovery_codes()
    {
        var user = await SeedVerifiedUserAsync(phoneNumber: "+15550004444");

        await using var before = As(user.Id, user.Email);
        var empty = await before.Sender.Send(new GetMyMfaStatusQuery());
        Assert.True(empty.IsSuccess);
        Assert.Empty(empty.Value!.EnabledChannels);
        Assert.Equal(0, empty.Value.RecoveryCodesRemaining);
        Assert.True(empty.Value.HasPhoneNumber);
        Assert.False(empty.Value.HasDevicePushToken);
        Assert.True(empty.Value.HasEmail);

        await using var enable = As(user.Id, user.Email);
        await enable.Sender.Send(new EnableMfaCommand(MfaChannel.Email));

        await using var after = As(user.Id, user.Email);
        var status = await after.Sender.Send(new GetMyMfaStatusQuery());
        Assert.Equal([MfaChannel.Email], status.Value!.EnabledChannels);
        Assert.Equal(8, status.Value.RecoveryCodesRemaining);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static readonly PasswordHasher StaticPasswordHasher = new();

    private async Task<User> SeedVerifiedUserAsync(string? phoneNumber = null)
    {
        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            Email = $"mfa-{Uid()}@test.local",
            FirstName = "Mfa User",
            PasswordHash = StaticPasswordHasher.HashPassword(KnownPassword),
            IsActive = true,
            EmailVerified = true,
            Mfa = new MfaSettings { UserId = userId },
            Notifications = new NotificationSettings { UserId = userId }
        };

        if (phoneNumber is not null)
        {
            user.PhoneNumbers.Add(new PhoneNumber { Id = Guid.NewGuid(), UserId = user.Id, Number = phoneNumber, IsVerified = true });
        }

        // MFA-verified logins issue a real session — that needs a usable workspace
        // membership now (batch A2), so seed one alongside the user.
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"ws-{Uid()}" };
        user.LastWorkspaceId = workspace.Id;

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = user.Id, WorkspaceId = workspace.Id,
            RoleId = UserRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();

        return user;
    }

    private async Task<User> SeedUnverifiedUserAsync()
    {
        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            Email = $"mfa-{Uid()}@test.local",
            FirstName = "Mfa User",
            PasswordHash = StaticPasswordHasher.HashPassword(KnownPassword),
            IsActive = true,
            EmailVerified = false,
            Mfa = new MfaSettings { UserId = userId },
            Notifications = new NotificationSettings { UserId = userId }
        };

        await using var db = SeedDb();
        db.Users.Add(user);
        await db.SaveChangesAsync();

        return user;
    }

    /// <summary>Seeds a user with TOTP already fully enabled. Returns the user and their raw TOTP secret.</summary>
    private async Task<(User User, string Secret)> SeedUserWithTotpEnabledAsync()
    {
        var user = await SeedVerifiedUserAsync();
        var secret = Base32Encoding.ToString(KeyGeneration.GenerateRandomKey(20));

        await using var protectorCtx = AsAnon();
        var encrypted = protectorCtx.Get<ITotpSecretProtector>().Encrypt(secret);

        await using var db = SeedDb();
        var stored = db.Users.Include(u => u.Mfa).Single(u => u.Id == user.Id);
        stored.Mfa.IsTotpMfaEnabled = true;
        stored.Mfa.TotpEnabledAt = DateTimeOffset.UtcNow;
        stored.Mfa.TotpSecretEncrypted = encrypted;
        await db.SaveChangesAsync();

        return (user, secret);
    }

    private async Task<(User User, string _)> SeedUserWithEmailMfaEnabledAsync()
    {
        var user = await SeedVerifiedUserAsync();

        await using var db = SeedDb();
        db.Users.Include(u => u.Mfa).Single(u => u.Id == user.Id).Mfa.IsEmailMfaEnabled = true;
        await db.SaveChangesAsync();

        return (user, string.Empty);
    }

    // ── Phase 19b: single-use challenge, atomic consumption, atomic wrong-code counter ──

    /// <summary>A challenge becomes a session once: redeeming the same challenge token a second time is refused, even with a valid code.</summary>
    [Fact]
    public async Task A_challenge_token_can_be_redeemed_only_once()
    {
        var (user, secret) = await SeedUserWithTotpEnabledAsync();
        await using var loginCtx = AsAnon();
        var challenge = (await loginCtx.Sender.Send(new LoginQuery(user.Email, KnownPassword))).Value!.MfaChallengeToken;

        await using var first = AsAnon();
        Assert.True((await first.Sender.Send(new VerifyMfaCommand(challenge, GenerateTotpCode(secret), MfaChannel.Totp))).IsSuccess);

        await using var replay = AsAnon();
        var again = await replay.Sender.Send(new VerifyMfaCommand(challenge, GenerateTotpCode(secret), MfaChannel.Totp));

        Assert.False(again.IsSuccess);
        Assert.Equal("Auth.InvalidMfaChallenge", again.Error.Code);
    }

    /// <summary>A wrong code does not burn the challenge: the person can retry with the right one.</summary>
    [Fact]
    public async Task A_wrong_code_does_not_consume_the_challenge()
    {
        var (user, secret) = await SeedUserWithTotpEnabledAsync();
        await using var loginCtx = AsAnon();
        var challenge = (await loginCtx.Sender.Send(new LoginQuery(user.Email, KnownPassword))).Value!.MfaChallengeToken;

        await using var wrong = AsAnon();
        Assert.Equal("Auth.InvalidMfaCode", (await wrong.Sender.Send(new VerifyMfaCommand(challenge, "000000", MfaChannel.Totp))).Error.Code);

        await using var right = AsAnon();
        Assert.True((await right.Sender.Send(new VerifyMfaCommand(challenge, GenerateTotpCode(secret), MfaChannel.Totp))).IsSuccess);
    }

    /// <summary>Two parallel submissions of the same challenge with a valid code produce exactly one session.</summary>
    [Fact]
    public async Task Parallel_redemptions_of_one_challenge_produce_one_session()
    {
        var (user, secret) = await SeedUserWithTotpEnabledAsync();
        await using var loginCtx = AsAnon();
        var challenge = (await loginCtx.Sender.Send(new LoginQuery(user.Email, KnownPassword))).Value!.MfaChallengeToken;
        var code = GenerateTotpCode(secret);

        var results = await Task.WhenAll(Enumerable.Range(0, 6).Select(async _ =>
        {
            await using var ctx = AsAnon();
            return await ctx.Sender.Send(new VerifyMfaCommand(challenge, code, MfaChannel.Totp));
        }));

        Assert.Equal(1, results.Count(r => r.IsSuccess));
        Assert.All(results.Where(r => !r.IsSuccess), r => Assert.Equal("Auth.InvalidMfaChallenge", r.Error.Code));
    }

    /// <summary>One recovery code signs in once even when two sign-ins (two challenges) submit it in parallel.</summary>
    [Fact]
    public async Task A_recovery_code_used_in_parallel_signs_in_only_once()
    {
        var user = await SeedVerifiedUserAsync();
        await using var ctx1 = As(user.Id, user.Email);
        var enable = await ctx1.Sender.Send(new EnableMfaCommand(MfaChannel.Totp));
        await using var ctx2 = As(user.Id, user.Email);
        var recoveryCode = (await ctx2.Sender.Send(new ConfirmMfaCommand(MfaChannel.Totp, GenerateTotpCode(enable.Value!.Secret!)))).Value!.RecoveryCodes[0];

        var challenges = new List<string>();
        for (var i = 0; i < 4; i++)
        {
            await using var login = AsAnon();
            challenges.Add((await login.Sender.Send(new LoginQuery(user.Email, KnownPassword))).Value!.MfaChallengeToken);
        }

        var results = await Task.WhenAll(challenges.Select(async challenge =>
        {
            await using var ctx = AsAnon();
            return await ctx.Sender.Send(new VerifyMfaCommand(challenge, recoveryCode, MfaChannel.Totp));
        }));

        Assert.Equal(1, results.Count(r => r.IsSuccess));
    }

    /// <summary>One emailed code signs in once even when two sign-ins (two challenges) submit it in parallel.</summary>
    [Fact]
    public async Task An_emailed_code_used_in_parallel_signs_in_only_once()
    {
        var (user, _) = await SeedUserWithEmailMfaEnabledAsync();
        await using var l1 = AsAnon();
        var c1 = (await l1.Sender.Send(new LoginQuery(user.Email, KnownPassword))).Value!.MfaChallengeToken;
        await using var l2 = AsAnon();
        var c2 = (await l2.Sender.Send(new LoginQuery(user.Email, KnownPassword))).Value!.MfaChallengeToken;

        await using var send = AsAnon();
        var email = send.Get<CapturingEmailSender>();
        Assert.True((await send.Sender.Send(new SendMfaCodeCommand(c1, MfaChannel.Email))).IsSuccess);
        var code = ExtractCode(email.LastBody!);

        var results = await Task.WhenAll(new[] { c1, c2 }.Select(async challenge =>
        {
            await using var ctx = AsAnon();
            return await ctx.Sender.Send(new VerifyMfaCommand(challenge, code, MfaChannel.Email));
        }));

        Assert.Equal(1, results.Count(r => r.IsSuccess));
    }

    /// <summary>
    /// Ten wrong codes sent in parallel are all counted (a tracked read-modify-write would lose increments), so the
    /// account ends up locked, and the correct code is refused afterwards like on the password path.
    /// </summary>
    [Fact]
    public async Task Parallel_wrong_mfa_codes_are_all_counted_and_lock_the_account()
    {
        var (user, secret) = await SeedUserWithTotpEnabledAsync();
        await using var loginCtx = AsAnon();
        var challenge = (await loginCtx.Sender.Send(new LoginQuery(user.Email, KnownPassword))).Value!.MfaChallengeToken;

        await Task.WhenAll(Enumerable.Range(0, User.MaxFailedLogins).Select(async _ =>
        {
            await using var ctx = AsAnon();
            await ctx.Sender.Send(new VerifyMfaCommand(challenge, "000000", MfaChannel.Totp));
        }));

        await using var db = SeedDb();
        var row = await db.Users.AsNoTracking().SingleAsync(u => u.Id == user.Id);
        Assert.True(row.LockedUntil > DateTimeOffset.UtcNow);

        await using var late = AsAnon();
        var refused = await late.Sender.Send(new VerifyMfaCommand(challenge, GenerateTotpCode(secret), MfaChannel.Totp));
        Assert.False(refused.IsSuccess);
    }

    private static string GenerateTotpCode(string secretBase32) =>
        new Totp(Base32Encoding.ToBytes(secretBase32)).ComputeTotp();

    /// <summary>Pulls the 6-digit numeric code out of a "Your verification code is: 123456\n..." style message.</summary>
    private static string ExtractCode(string message)
    {
        const string marker = "code is: ";
        var start = message.IndexOf(marker, StringComparison.Ordinal) + marker.Length;
        // The email body is HTML now (the code sits in a paragraph followed by <br>); SMS/WhatsApp stay plain text.
        var end = message.IndexOfAny(['\n', '<'], start);
        return end > start ? message[start..end] : message[start..];
    }

    private static string Sha256(string input)
    {
        var bytes = Encoding.UTF8.GetBytes(input);
        return Convert.ToHexString(SHA256.HashData(bytes));
    }
}
