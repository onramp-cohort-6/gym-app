using Microsoft.EntityFrameworkCore;
using OtpNet;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Policy;
using Core.Application.Features.Account.Commands.ConfirmMfa;
using Core.Application.Features.Account.Commands.DeactivateAccount;
using Core.Application.Features.Account.Commands.DisableMfa;
using Core.Application.Features.Account.Commands.EnableMfa;
using Core.Application.Features.Account.Commands.ResendEmailVerification;
using Core.Application.Features.Account.Commands.RevokeSession;
using Core.Application.Features.Auth.Commands.Register;
using Core.Application.Features.Auth.Commands.SendMfaCode;
using Core.Application.Features.Auth.Commands.VerifyEmail;
using Core.Application.Features.Auth.Commands.VerifyMfa;
using Core.Application.Features.Auth.Queries.Login;
using Core.Application.Features.Integrations.Commands.SendTestEmail;
using Core.Application.Features.Workspaces.Commands.InviteWorkspaceMember;
using Core.Domain.Identity;
using Core.Infrastructure.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// S1: the <c>[RequiresCapability]</c> pipeline gate and the degrade rules. "Inactive" =
/// Logging-like senders (<c>DeliversExternally = false</c>, the shipped default config);
/// "active" = the Capturing* senders, which model a working provider.
/// </summary>
[Collection("Integration")]
public sealed class CapabilityGateTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private const string KnownPassword = "Str0ng!Passw0rd#1";
    private static readonly PasswordHasher StaticPasswordHasher = new();

    private static void AssertDisabled<T>(Result<T> r) => AssertDisabled((Result)r);

    private static void AssertDisabled(Result r)
    {
        Assert.False(r.IsSuccess);
        Assert.Equal("Feature.Disabled", r.Error.Code);
        Assert.Equal(ErrorType.Forbidden, r.Error.Type);
    }

    // ── Refused with 403 Feature.Disabled ───────────────────────────────────

    [Fact]
    public async Task ResendEmailVerification_is_refused_when_email_is_inactive()
    {
        var user = await SeedUserAsync();
        await using var ctx = AsWithInactiveServices(user.Id, user.Email);
        AssertDisabled(await ctx.Sender.Send(new ResendEmailVerificationCommand()));
    }

    [Fact]
    public async Task VerifyEmail_is_refused_when_email_is_inactive()
    {
        await using var ctx = AsAnonWithInactiveServices();
        AssertDisabled(await ctx.Sender.Send(new VerifyEmailCommand("some-token")));
    }

    [Theory]
    [InlineData(MfaChannel.Email)]
    [InlineData(MfaChannel.Sms)]
    [InlineData(MfaChannel.WhatsApp)]
    [InlineData(MfaChannel.PushNotification)]
    public async Task EnableMfa_non_totp_channels_are_refused_when_their_service_is_inactive(MfaChannel channel)
    {
        var user = await SeedUserAsync();
        await using var ctx = AsWithInactiveServices(user.Id, user.Email);
        AssertDisabled(await ctx.Sender.Send(new EnableMfaCommand(channel)));
    }

    [Theory]
    [InlineData(MfaChannel.Email)]
    [InlineData(MfaChannel.Sms)]
    [InlineData(MfaChannel.WhatsApp)]
    [InlineData(MfaChannel.PushNotification)]
    public async Task ConfirmMfa_non_totp_channels_are_refused_when_their_service_is_inactive(MfaChannel channel)
    {
        var user = await SeedUserAsync();
        await using var ctx = AsWithInactiveServices(user.Id, user.Email);
        AssertDisabled(await ctx.Sender.Send(new ConfirmMfaCommand(channel, "123456")));
    }

    [Theory]
    [InlineData(MfaChannel.Email)]
    [InlineData(MfaChannel.Sms)]
    [InlineData(MfaChannel.WhatsApp)]
    [InlineData(MfaChannel.PushNotification)]
    public async Task SendMfaCode_non_totp_channels_are_refused_when_their_service_is_inactive(MfaChannel channel)
    {
        await using var ctx = AsAnonWithInactiveServices();
        AssertDisabled(await ctx.Sender.Send(new SendMfaCodeCommand("any-token", channel)));
    }

    [Theory]
    [InlineData(MfaChannel.Email)]
    [InlineData(MfaChannel.Sms)]
    [InlineData(MfaChannel.WhatsApp)]
    [InlineData(MfaChannel.PushNotification)]
    public async Task VerifyMfa_non_totp_channels_are_refused_when_their_service_is_inactive(MfaChannel channel)
    {
        await using var ctx = AsAnonWithInactiveServices();
        AssertDisabled(await ctx.Sender.Send(new VerifyMfaCommand("any-token", "123456", channel)));
    }

    [Fact]
    public async Task InviteWorkspaceMember_is_refused_when_email_is_inactive()
    {
        var user = await SeedUserAsync();
        await using var ctx = AsWithInactiveServices(user.Id, user.Email);
        AssertDisabled(await ctx.Sender.Send(
            new InviteWorkspaceMemberCommand(user.LastWorkspaceId!.Value, $"new-{Uid()}@test.local", UserRoleId)));
    }

    [Fact]
    public async Task SendTestEmail_is_refused_when_email_is_inactive()
    {
        var admin = await SeedUserAsync(platformAdmin: true);
        await using var ctx = AsWithInactiveServices(admin.Id, admin.Email);
        AssertDisabled(await ctx.Sender.Send(new SendTestEmailCommand(Guid.NewGuid(), "to@test.local", "s", "b")));
    }

    // ── Never refused: they degrade ─────────────────────────────────────────

    [Fact]
    public async Task Register_succeeds_without_token_or_email_when_email_is_inactive()
    {
        var email = $"reg-{Uid()}@test.local";
        await using var ctx = AsAnonWithInactiveServices();
        var result = await ctx.Sender.Send(new RegisterCommand(email, KnownPassword, "Reg User", null));

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Null(ctx.Get<IEmailSender>().As<CapturingEmailSender>().LastToEmail);

        await using var db = SeedDb();
        Assert.False(await db.EmailVerificationTokens.AnyAsync(t => t.UserId == result.Value));
    }

    [Fact]
    public async Task Register_still_creates_token_and_sends_email_when_email_is_active()
    {
        var email = $"reg-{Uid()}@test.local";
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new RegisterCommand(email, KnownPassword, "Reg User", null));

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.Equal(email, ctx.Get<IEmailSender>().As<CapturingEmailSender>().LastToEmail);

        await using var db = SeedDb();
        Assert.True(await db.EmailVerificationTokens.AnyAsync(t => t.UserId == result.Value));
    }

    [Fact]
    public async Task Login_with_only_an_email_mfa_channel_and_inactive_email_logs_in_without_a_challenge()
    {
        var user = await SeedUserAsync(emailMfa: true);
        await using var ctx = AsAnonWithInactiveServices();
        var login = await ctx.Sender.Send(new LoginQuery(user.Email, KnownPassword));

        Assert.True(login.IsSuccess, login.Error?.Message);
        Assert.False(login.Value!.RequiresMfa);
        Assert.NotEmpty(login.Value.AccessToken);
    }

    [Fact]
    public async Task Login_with_totp_and_email_mfa_and_inactive_email_challenges_with_totp_only()
    {
        var user = await SeedUserAsync(emailMfa: true, totpSecret: Base32Encoding.ToString(KeyGeneration.GenerateRandomKey(20)));
        await using var ctx = AsAnonWithInactiveServices();
        var login = await ctx.Sender.Send(new LoginQuery(user.Email, KnownPassword));

        Assert.True(login.IsSuccess, login.Error?.Message);
        Assert.True(login.Value!.RequiresMfa);
        Assert.Equal([MfaChannel.Totp], login.Value.AvailableChannels!);
    }

    [Fact]
    public async Task Login_with_email_mfa_and_active_email_still_challenges()
    {
        var user = await SeedUserAsync(emailMfa: true);
        await using var ctx = AsAnon();
        var login = await ctx.Sender.Send(new LoginQuery(user.Email, KnownPassword));

        Assert.True(login.IsSuccess);
        Assert.True(login.Value!.RequiresMfa);
        Assert.Contains(MfaChannel.Email, login.Value.AvailableChannels!);
    }

    [Fact]
    public async Task DisableMfa_for_a_channel_whose_service_is_inactive_still_works()
    {
        var user = await SeedUserAsync(emailMfa: true);
        await using var ctx = AsWithInactiveServices(user.Id, user.Email);
        var result = await ctx.Sender.Send(new DisableMfaCommand(MfaChannel.Email, KnownPassword, null));

        Assert.True(result.IsSuccess, result.Error?.Message);
        await using var db = SeedDb();
        Assert.False(db.Users.Include(u => u.Mfa).Single(u => u.Id == user.Id).Mfa.IsEmailMfaEnabled);
    }

    [Fact]
    public async Task Totp_enable_confirm_login_and_verify_work_when_every_service_is_inactive()
    {
        var user = await SeedUserAsync();

        await using var c1 = AsWithInactiveServices(user.Id, user.Email);
        var enable = await c1.Sender.Send(new EnableMfaCommand(MfaChannel.Totp));
        Assert.True(enable.IsSuccess, enable.Error?.Message);

        await using var c2 = AsWithInactiveServices(user.Id, user.Email);
        var confirm = await c2.Sender.Send(new ConfirmMfaCommand(MfaChannel.Totp, Code(enable.Value!.Secret!)));
        Assert.True(confirm.IsSuccess, confirm.Error?.Message);

        await using var c3 = AsAnonWithInactiveServices();
        var login = await c3.Sender.Send(new LoginQuery(user.Email, KnownPassword));
        Assert.True(login.Value!.RequiresMfa);
        Assert.Equal([MfaChannel.Totp], login.Value.AvailableChannels!);

        await using var c4 = AsAnonWithInactiveServices();
        var verify = await c4.Sender.Send(new VerifyMfaCommand(login.Value.MfaChallengeToken, Code(enable.Value.Secret!), MfaChannel.Totp));
        Assert.True(verify.IsSuccess, verify.Error?.Message);
    }

    [Fact]
    public async Task Security_alert_keeps_the_in_app_notification_and_drops_email_and_sms_when_inactive()
    {
        var user = await SeedUserAsync(phone: "+15550001111");
        await using var ctx = AsWithInactiveServices(user.Id, user.Email);
        await ctx.Get<ISecurityAlertDispatcher>().NotifyAsync(user.Id, SecurityAlertType.MfaDisabled);

        Assert.Null(ctx.Get<IEmailSender>().As<CapturingEmailSender>().LastToEmail);
        Assert.Null(ctx.Get<ISmsSender>().As<CapturingSmsSender>().LastToPhoneNumber);
        await using var db = SeedDb();
        Assert.Equal(1, await db.UserNotifications.CountAsync(n => n.UserId == user.Id));
    }

    [Fact]
    public async Task Security_alert_sends_email_and_sms_when_services_are_active()
    {
        var user = await SeedUserAsync(phone: "+15550002222");
        await using var ctx = AsAnon();
        await ctx.Get<ISecurityAlertDispatcher>().NotifyAsync(user.Id, SecurityAlertType.MfaDisabled);

        Assert.Equal(user.Email, ctx.Get<IEmailSender>().As<CapturingEmailSender>().LastToEmail);
        Assert.Equal("+15550002222", ctx.Get<ISmsSender>().As<CapturingSmsSender>().LastToPhoneNumber);
    }

    [Fact]
    public async Task RevokeSession_and_DeactivateAccount_work_with_verification_required_but_email_inactive()
    {
        await SetRequireEmailVerificationAsync(true);
        try
        {
            var user = await SeedUserAsync(verified: false);

            await using var c1 = AsWithInactiveServices(user.Id, user.Email);
            var revoke = await c1.Sender.Send(new RevokeSessionCommand(Guid.NewGuid()));
            Assert.NotEqual("Auth.EmailNotVerified", revoke.Error?.Code);
            Assert.NotEqual("Feature.Disabled", revoke.Error?.Code);

            await using var c2 = AsWithInactiveServices(user.Id, user.Email);
            var deactivate = await c2.Sender.Send(new DeactivateAccountCommand());
            Assert.True(deactivate.IsSuccess, deactivate.Error?.Message);
        }
        finally
        {
            await SetRequireEmailVerificationAsync(false);
        }
    }

    [Fact]
    public async Task Verification_gate_still_blocks_unverified_users_when_email_is_active()
    {
        await SetRequireEmailVerificationAsync(true);
        try
        {
            var user = await SeedUserAsync(verified: false);
            await using var ctx = As(user.Id, user.Email);
            var result = await ctx.Sender.Send(new DeactivateAccountCommand());
            Assert.Equal("Auth.EmailNotVerified", result.Error.Code);
        }
        finally
        {
            await SetRequireEmailVerificationAsync(false);
        }
    }

    // ── helpers ─────────────────────────────────────────────────────────────

    private static string Code(string secret) => new Totp(Base32Encoding.ToBytes(secret)).ComputeTotp();

    private async Task<User> SeedUserAsync(
        bool verified = true, bool emailMfa = false, string? totpSecret = null, string? phone = null, bool platformAdmin = false)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id,
            Email = $"gate-{Uid()}@test.local",
            FirstName = "Gate User",
            PasswordHash = StaticPasswordHasher.HashPassword(KnownPassword),
            IsActive = true,
            EmailVerified = verified,
            IsPlatformAdmin = platformAdmin,
            Mfa = new MfaSettings { UserId = id, IsEmailMfaEnabled = emailMfa },
            Notifications = new NotificationSettings { UserId = id }
        };
        if (phone is not null)
            user.PhoneNumbers.Add(new PhoneNumber { Id = Guid.NewGuid(), UserId = id, Number = phone, IsVerified = true });

        if (totpSecret is not null)
        {
            await using var protector = AsAnon();
            user.Mfa.TotpSecretEncrypted = protector.Get<ITotpSecretProtector>().Encrypt(totpSecret);
            user.Mfa.IsTotpMfaEnabled = true;
            user.Mfa.TotpEnabledAt = DateTimeOffset.UtcNow;
        }

        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"ws-{Uid()}" };
        user.LastWorkspaceId = workspace.Id;

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = id, WorkspaceId = workspace.Id, RoleId = AdminRoleId,
            IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
        return user;
    }
}

internal static class SenderCastExtensions
{
    public static T As<T>(this object o) where T : class => (T)o;
}
