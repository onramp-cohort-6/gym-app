using Core.Application.Common.Interfaces;
using Core.Application.Features.Account.Commands.ResendEmailVerification;
using Core.Application.Features.Account.Commands.RevokeOtherSessions;
using Core.Application.Features.Account.Commands.VerifyEmailCode;
using Core.Application.Features.Auth.Commands.Register;
using Core.Application.Features.Auth.Commands.VerifyEmail;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Integration tests for the email-verification flow: register issues a one-time code (S9), the
/// code confirms the email once, resend is a no-op for a verified user, the old link-token
/// endpoint still honours tokens issued before S9 (once only), and the "restricted actions" gate
/// blocks/unblocks a real self-service command based on verification state.
/// The code flow, sign-in gate, correction and override are covered by <see cref="EmailVerificationCodeTests"/>.
/// </summary>
[Collection("Integration")]
public sealed class AccountEmailVerificationTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    [Fact]
    public async Task Register_creates_an_unverified_user_and_a_verification_code()
    {
        var email = $"verify-{Uid()}@test.local";
        await using var ctx = AsAnon();
        var reg = await ctx.Sender.Send(new RegisterCommand(email, "P@ssw0rd1234!", "Verify User", null));
        Assert.True(reg.IsSuccess);

        await using var db = SeedDb();
        var user = db.Users.Single(u => u.Id == reg.Value);
        Assert.False(user.EmailVerified);
        var token = Assert.Single(db.EmailVerificationTokens.Where(t => t.UserId == user.Id));
        Assert.True(token.IsCode);
    }

    [Fact]
    public async Task Gated_command_is_blocked_until_email_is_verified_then_succeeds_after()
    {
        // The gate is seeded OFF app-wide — opt in explicitly, restore in finally.
        await SetRequireEmailVerificationAsync(true);
        try
        {
            var email = $"verify-{Uid()}@test.local";
            await using var regCtx = AsAnon();
            var reg = await regCtx.Sender.Send(new RegisterCommand(email, "P@ssw0rd1234!", "Verify User", null));
            Assert.True(reg.IsSuccess);
            var code = regCtx.Get<CapturingEmailSender>().LastTemplate!.Variables["CODE"];
            var sessionId = Guid.NewGuid();

            // Unverified — a gated self-service command must be rejected
            await using var ctx1 = As(reg.Value!, email, sessionId);
            var blocked = await ctx1.Sender.Send(new RevokeOtherSessionsCommand());
            Assert.False(blocked.IsSuccess);
            Assert.Equal("Auth.EmailNotVerified", blocked.Error.Code);

            await using var verifyCtx = As(reg.Value!, email, sessionId);
            var verify = await verifyCtx.Sender.Send(new VerifyEmailCodeCommand(code));
            Assert.True(verify.IsSuccess, $"Expected success but got: {verify.Error.Message}");

            // Verified — the same gated command must now succeed
            await using var ctx2 = As(reg.Value!, email, sessionId);
            var allowed = await ctx2.Sender.Send(new RevokeOtherSessionsCommand());
            Assert.True(allowed.IsSuccess, $"Expected success but got: {allowed.Error.Message}");
        }
        finally
        {
            await SetRequireEmailVerificationAsync(false);
        }
    }

    [Fact]
    public async Task VerifyEmail_with_unknown_token_fails()
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new VerifyEmailCommand("not-a-real-token"));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.InvalidVerificationToken", result.Error.Code);
    }

    [Fact]
    public async Task VerifyEmail_token_cannot_be_reused()
    {
        var email = $"verify-{Uid()}@test.local";
        await using var regCtx = AsAnon();
        var reg = await regCtx.Sender.Send(new RegisterCommand(email, "P@ssw0rd1234!", "Verify User", null));

        // A link token as issued before S9 (nothing issues these any more, the endpoint still honours them).
        await using var ctx1 = AsAnon();
        var rawToken = await SeedLegacyTokenAsync(ctx1, reg.Value!);

        var first = await ctx1.Sender.Send(new VerifyEmailCommand(rawToken));
        Assert.True(first.IsSuccess);

        await using var ctx2 = AsAnon();
        var second = await ctx2.Sender.Send(new VerifyEmailCommand(rawToken));
        Assert.False(second.IsSuccess);
        Assert.Equal("Auth.InvalidVerificationToken", second.Error.Code);
    }

    [Fact]
    public async Task ResendEmailVerification_for_already_verified_user_is_a_no_op_success()
    {
        var email = $"verify-{Uid()}@test.local";
        await using var regCtx = AsAnon();
        var reg = await regCtx.Sender.Send(new RegisterCommand(email, "P@ssw0rd1234!", "Verify User", null));

        await using var db = SeedDb();
        db.Users.Single(u => u.Id == reg.Value).EmailVerified = true;
        await db.SaveChangesAsync();

        await using var ctx = As(reg.Value!, email);
        var result = await ctx.Sender.Send(new ResendEmailVerificationCommand());
        Assert.True(result.IsSuccess);
    }

    private async Task<string> SeedLegacyTokenAsync(TestContext ctx, Guid userId)
    {
        var raw = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
        await using var db = SeedDb();
        db.EmailVerificationTokens.Add(new EmailVerificationToken
        {
            Id = Guid.NewGuid(), UserId = userId, TokenHash = ctx.Get<ITokenHasher>().Hash(raw),
            ExpiresAt = DateTimeOffset.UtcNow.AddHours(1),
        });
        await db.SaveChangesAsync();
        return raw;
    }
}
