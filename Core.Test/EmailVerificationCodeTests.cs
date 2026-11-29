using Microsoft.EntityFrameworkCore;
using Core.Application.Common.Email;
using Core.Application.Common.Interfaces;
using Core.Application.Features.Account.Commands.CorrectEmail;
using Core.Application.Features.Account.Commands.ResendEmailVerification;
using Core.Application.Features.Account.Commands.VerifyEmailCode;
using Core.Application.Features.Account.Queries.GetMyAddresses;
using Core.Application.Features.Auth.Commands.Register;
using Core.Application.Features.Auth.Commands.VerifyEmail;
using Core.Application.Features.Platform.Commands.SetUserEmailVerification;
using Core.Application.Features.Policy.Queries.GetMyPolicy;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// S9: the one-time email-verification code, the sign-in gate that forces it, the correct-your-email
/// route, the support override and the automatic suspension of the gate while email is failing.
/// The gate flag (<c>AppSettings.RequireEmailVerification</c>) is shared by the whole collection,
/// so every test that needs it ON restores it in a <c>finally</c>.
/// </summary>
[Collection("Integration")]
public sealed class EmailVerificationCodeTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private static readonly PasswordHasherStub Hasher = new();

    // ── issuing ────────────────────────────────────────────────────────────

    [Fact]
    public async Task Register_sends_a_six_digit_code_through_the_shared_template()
    {
        var email = $"code-{Uid()}@test.local";
        await using var ctx = AsAnon();

        var reg = await ctx.Sender.Send(new RegisterCommand(email, "P@ssw0rd1234!", "Code User", null));

        Assert.True(reg.IsSuccess);
        var sent = ctx.Get<CapturingEmailSender>();
        Assert.Equal(email, sent.LastToEmail);
        Assert.NotNull(sent.LastTemplate);
        Assert.Equal("code-email", sent.LastTemplate!.TemplateAlias);
        Assert.Matches(@"^\d{6}$", sent.LastTemplate.Variables["CODE"]);
        Assert.Equal("15", sent.LastTemplate.Variables["EXPIRES_MINUTES"]);
        await using var db = SeedDb();
        var row = Assert.Single(db.EmailVerificationTokens.Where(t => t.UserId == reg.Value));
        Assert.True(row.IsCode);
        Assert.NotEqual(sent.LastTemplate.Variables["CODE"], row.TokenHash);   // stored hashed, never plain
    }

    [Fact]
    public async Task The_correct_code_verifies_the_email_once()
    {
        var user = await SeedUserAsync(verified: false);
        await using var ctx = As(user.Id, user.Email!);
        var code = await RequestCodeAsync(ctx);

        var ok = await ctx.Sender.Send(new VerifyEmailCodeCommand(code));
        Assert.True(ok.IsSuccess, ok.Error.Message);

        await using var db = SeedDb();
        Assert.True(db.Users.Single(u => u.Id == user.Id).EmailVerified);
        Assert.True(await db.ActivityLogs.AnyAsync(a => a.Action == "EmailVerified" && a.EntityId == user.Id));

        // A second caller context for an already verified user is a no-op success, never an error.
        await using var again = As(user.Id, user.Email!);
        Assert.True((await again.Sender.Send(new VerifyEmailCodeCommand(code))).IsSuccess);
    }

    [Fact]
    public async Task A_wrong_code_is_refused_and_five_wrong_guesses_burn_the_code()
    {
        var user = await SeedUserAsync(verified: false);
        await using var ctx = As(user.Id, user.Email!);
        var code = await RequestCodeAsync(ctx);
        var wrong = code == "000000" ? "000001" : "000000";

        for (var i = 0; i < Core.Domain.Identity.EmailVerificationToken.MaxCodeAttempts; i++)
        {
            await using var attempt = As(user.Id, user.Email!);
            var bad = await attempt.Sender.Send(new VerifyEmailCodeCommand(wrong));
            Assert.Equal("Auth.InvalidVerificationCode", bad.Error.Code);
        }

        // Burned: even the right code no longer works; a new code must be requested.
        await using var late = As(user.Id, user.Email!);
        var burned = await late.Sender.Send(new VerifyEmailCodeCommand(code));
        Assert.Equal("Auth.InvalidVerificationCode", burned.Error.Code);
    }

    [Fact]
    public async Task A_new_code_retires_the_previous_one()
    {
        var user = await SeedUserAsync(verified: false);
        await using var first = As(user.Id, user.Email!);
        var oldCode = await RequestCodeAsync(first);
        await BackdateCodesAsync(user.Id);   // step past the resend cooldown

        await using var second = As(user.Id, user.Email!);
        var newCode = await RequestCodeAsync(second);

        await using var verify = As(user.Id, user.Email!);
        if (oldCode != newCode)
            Assert.Equal("Auth.InvalidVerificationCode", (await verify.Sender.Send(new VerifyEmailCodeCommand(oldCode))).Error.Code);
        Assert.True((await verify.Sender.Send(new VerifyEmailCodeCommand(newCode))).IsSuccess);
    }

    [Fact]
    public async Task Resending_twice_in_a_row_is_refused_by_the_cooldown()
    {
        var user = await SeedUserAsync(verified: false);
        await using var ctx = As(user.Id, user.Email!);
        Assert.True((await ctx.Sender.Send(new ResendEmailVerificationCommand())).IsSuccess);

        await using var again = As(user.Id, user.Email!);
        var refused = await again.Sender.Send(new ResendEmailVerificationCommand());

        Assert.Equal("Email.ResendTooSoon", refused.Error.Code);
    }

    [Fact]
    public async Task More_than_five_codes_in_an_hour_is_refused()
    {
        var user = await SeedUserAsync(verified: false);
        await using (var db = SeedDb())
        {
            for (var i = 0; i < VerificationCodeIssuer.MaxPerHour; i++)
                db.EmailVerificationTokens.Add(new EmailVerificationToken
                {
                    Id = Guid.NewGuid(), UserId = user.Id, TokenHash = $"seed-{Guid.NewGuid():N}",
                    ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(-1), ConsumedAt = DateTimeOffset.UtcNow, IsCode = true,
                    CreatedAt = DateTimeOffset.UtcNow,
                });
            await db.SaveChangesAsync();
        }

        await using var ctx = As(user.Id, user.Email!);
        var refused = await ctx.Sender.Send(new ResendEmailVerificationCommand());

        Assert.Equal("Email.TooManyCodes", refused.Error.Code);
    }

    [Fact]
    public async Task The_public_token_endpoint_never_accepts_a_code_but_still_accepts_a_legacy_link_token()
    {
        var user = await SeedUserAsync(verified: false);
        await using var ctx = As(user.Id, user.Email!);
        var code = await RequestCodeAsync(ctx);

        await using var anon = AsAnon();
        Assert.Equal("Auth.InvalidVerificationToken", (await anon.Sender.Send(new VerifyEmailCommand(code))).Error.Code);

        var raw = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
        await using (var db = SeedDb())
        {
            db.EmailVerificationTokens.Add(new EmailVerificationToken
            {
                Id = Guid.NewGuid(), UserId = user.Id, TokenHash = anon.Get<ITokenHasher>().Hash(raw),
                ExpiresAt = DateTimeOffset.UtcNow.AddHours(1),
            });
            await db.SaveChangesAsync();
        }
        Assert.True((await anon.Sender.Send(new VerifyEmailCommand(raw))).IsSuccess);
    }

    // ── the sign-in gate ───────────────────────────────────────────────────

    [Fact]
    public async Task An_unverified_user_is_blocked_everywhere_except_the_verification_routes()
    {
        await SetGateAsync(true);
        try
        {
            var user = await SeedUserAsync(verified: false);
            await using var ctx = As(user.Id, user.Email!);

            var blocked = await ctx.Sender.Send(new GetMyAddressesQuery());
            Assert.Equal("Auth.EmailVerificationRequired", blocked.Error.Code);

            // The routes the verification screen needs stay open.
            var policy = await ctx.Sender.Send(new GetMyPolicyQuery());
            Assert.True(policy.IsSuccess);
            Assert.True(policy.Value!.MustVerifyEmail);
            Assert.True((await ctx.Sender.Send(new ResendEmailVerificationCommand())).IsSuccess);

            var code = ctx.Get<CapturingEmailSender>().LastTemplate!.Variables["CODE"];
            Assert.True((await ctx.Sender.Send(new VerifyEmailCodeCommand(code))).IsSuccess);

            await using var verified = As(user.Id, user.Email!);
            Assert.True((await verified.Sender.Send(new GetMyAddressesQuery())).IsSuccess);
            Assert.False((await verified.Sender.Send(new GetMyPolicyQuery())).Value!.MustVerifyEmail);
        }
        finally
        {
            await SetGateAsync(false);
        }
    }

    [Fact]
    public async Task The_gate_stands_down_when_the_flag_is_off_or_email_is_inactive()
    {
        var user = await SeedUserAsync(verified: false);

        // Flag off (the seeded default): nobody is gated.
        await using (var off = As(user.Id, user.Email!))
            Assert.True((await off.Sender.Send(new GetMyAddressesQuery())).IsSuccess);

        await SetGateAsync(true);
        try
        {
            // Flag on but the email service is inactive: a code could never arrive, so nobody is gated.
            await using var inactive = AsWithInactiveServices(user.Id, user.Email!);
            Assert.True((await inactive.Sender.Send(new GetMyAddressesQuery())).IsSuccess);
            Assert.False((await inactive.Sender.Send(new GetMyPolicyQuery())).Value!.MustVerifyEmail);
        }
        finally
        {
            await SetGateAsync(false);
        }
    }

    [Fact]
    public async Task Username_only_users_and_platform_admins_are_never_gated()
    {
        await SetGateAsync(true);
        try
        {
            var usernameOnly = await SeedUserAsync(verified: false, email: null, username: $"u{Uid()}");
            var admin = await SeedUserAsync(verified: false, platformAdmin: true);

            await using var a = As(usernameOnly.Id, usernameOnly.Email ?? string.Empty);
            Assert.True((await a.Sender.Send(new GetMyAddressesQuery())).IsSuccess);

            await using var b = As(admin.Id, admin.Email!);
            Assert.True((await b.Sender.Send(new GetMyAddressesQuery())).IsSuccess);
        }
        finally
        {
            await SetGateAsync(false);
        }
    }

    [Fact]
    public async Task The_gate_is_suspended_automatically_while_email_is_failing_and_returns_when_a_send_succeeds()
    {
        await SetGateAsync(true);
        try
        {
            var user = await SeedUserAsync(verified: false);

            // Three failed sends in a row tip the service into "failing" and raise the alert once.
            await using (var failing = As(user.Id, user.Email!))
            {
                failing.Get<CapturingEmailSender>().FailSends = true;
                var issuer = failing.Get<IVerificationCodeIssuer>();
                var health = failing.Get<IEmailServiceHealth>();
                var dbUser = await failing.Get<Core.Application.Common.Interfaces.Repositories.IUserRepository>().GetByIdAsync(user.Id);

                for (var i = 0; i < IEmailServiceHealth.Threshold; i++)
                {
                    var failed = await issuer.IssueAsync(dbUser!, enforceCooldown: false, CancellationToken.None);
                    Assert.Equal("Email.SendFailed", failed.Error.Code);
                }
                Assert.True(health.IsFailing);

                // A fresh request in the same process now passes the gate (suspended), no lock-out.
                await using var during = As(user.Id, user.Email!);
                // (separate DI container, so mirror the failing state to prove the policy reads it)
                for (var i = 0; i < IEmailServiceHealth.Threshold; i++)
                    during.Get<IEmailServiceHealth>().RecordFailure();
                Assert.True((await during.Sender.Send(new GetMyAddressesQuery())).IsSuccess);
                Assert.False((await during.Sender.Send(new GetMyPolicyQuery())).Value!.MustVerifyEmail);

                // One good send lifts the suspension.
                health.RecordSuccess();
                Assert.False(health.IsFailing);
            }

            await using var healthy = As(user.Id, user.Email!);
            Assert.Equal("Auth.EmailVerificationRequired", (await healthy.Sender.Send(new GetMyAddressesQuery())).Error.Code);
        }
        finally
        {
            await SetGateAsync(false);
        }
    }

    [Fact]
    public void Email_health_counts_consecutive_failures_and_alerts_only_when_it_tips()
    {
        var health = new EmailServiceHealth();
        Assert.False(health.IsFailing);
        Assert.False(health.RecordFailure());
        Assert.False(health.RecordFailure());
        Assert.True(health.RecordFailure());    // third: tips over, alert once
        Assert.True(health.IsFailing);
        Assert.NotNull(health.FailingSince);
        Assert.False(health.RecordFailure());   // already failing: no second alert
        health.RecordSuccess();
        Assert.False(health.IsFailing);
        Assert.Null(health.FailingSince);
    }

    // ── correct your email ─────────────────────────────────────────────────

    [Fact]
    public async Task An_unverified_user_can_correct_their_email_and_gets_a_new_code_there()
    {
        var user = await SeedUserAsync(verified: false);
        var fixedEmail = $"fixed-{Uid()}@test.local";
        await using var ctx = As(user.Id, user.Email!);
        var oldCode = await RequestCodeAsync(ctx);

        var result = await ctx.Sender.Send(new CorrectEmailCommand(fixedEmail));
        Assert.True(result.IsSuccess, result.Error.Message);

        var sent = ctx.Get<CapturingEmailSender>();
        Assert.Equal(fixedEmail, sent.LastToEmail);
        var newCode = sent.LastTemplate!.Variables["CODE"];

        await using var db = SeedDb();
        Assert.Equal(fixedEmail, db.Users.Single(u => u.Id == user.Id).Email);
        Assert.True(await db.ActivityLogs.AnyAsync(a => a.Action == "EmailCorrected" && a.EntityId == user.Id));

        await using var verify = As(user.Id, fixedEmail);
        if (oldCode != newCode)
            Assert.Equal("Auth.InvalidVerificationCode", (await verify.Sender.Send(new VerifyEmailCodeCommand(oldCode))).Error.Code);
        Assert.True((await verify.Sender.Send(new VerifyEmailCodeCommand(newCode))).IsSuccess);
    }

    [Fact]
    public async Task Correcting_the_email_is_refused_when_taken_unchanged_or_already_verified()
    {
        var user = await SeedUserAsync(verified: false);
        var other = await SeedUserAsync(verified: true);
        await using var ctx = As(user.Id, user.Email!);

        Assert.Equal("User.EmailTaken", (await ctx.Sender.Send(new CorrectEmailCommand(other.Email))).Error.Code);
        Assert.Equal("Email.Unchanged", (await ctx.Sender.Send(new CorrectEmailCommand(user.Email))).Error.Code);

        await using var verified = As(other.Id, other.Email!);
        Assert.Equal("Email.AlreadyVerified", (await verified.Sender.Send(new CorrectEmailCommand($"new-{Uid()}@test.local"))).Error.Code);
    }

    // ── support override ───────────────────────────────────────────────────

    [Fact]
    public async Task The_platform_admin_can_mark_an_email_verified_and_it_is_logged()
    {
        var admin = await SeedUserAsync(platformAdmin: true);
        var target = await SeedUserAsync(verified: false);
        await using var ctx = As(admin.Id, admin.Email!);

        var result = await ctx.Sender.Send(new SetUserEmailVerificationCommand(target.Id, null, MarkVerified: true));

        Assert.True(result.IsSuccess, result.Error.Message);
        await using var db = SeedDb();
        Assert.True(db.Users.Single(u => u.Id == target.Id).EmailVerified);
        Assert.True(await db.ActivityLogs.AnyAsync(a => a.Action == "EmailVerificationOverride" && a.EntityId == target.Id && a.UserId == admin.Id));
    }

    [Fact]
    public async Task Replacing_an_email_through_the_override_leaves_it_unverified_and_sends_a_code()
    {
        var admin = await SeedUserAsync(platformAdmin: true);
        var target = await SeedUserAsync(verified: true);
        var replacement = $"swap-{Uid()}@test.local";
        await using var ctx = As(admin.Id, admin.Email!);

        var result = await ctx.Sender.Send(new SetUserEmailVerificationCommand(target.Id, replacement, MarkVerified: false));

        Assert.True(result.IsSuccess, result.Error.Message);
        await using var db = SeedDb();
        var row = db.Users.Single(u => u.Id == target.Id);
        Assert.Equal(replacement, row.Email);
        Assert.False(row.EmailVerified);
        Assert.Equal(replacement, ctx.Get<CapturingEmailSender>().LastToEmail);
    }

    [Fact]
    public async Task A_support_user_overrides_only_members_of_granted_organisations_and_never_the_platform_admin()
    {
        var granted = await SeedWorkspaceAsync();
        var foreign = await SeedWorkspaceAsync();
        var assistant = await SeedUserAsync(assistant: true);
        var inScope = await SeedUserAsync(verified: false, workspace: granted);
        var outOfScope = await SeedUserAsync(verified: false, workspace: foreign);
        var admin = await SeedUserAsync(platformAdmin: true, verified: false);
        await using (var db = SeedDb())
        {
            db.AssistantGrants.Add(new AssistantGrant { Id = Guid.NewGuid(), UserId = assistant.Id, WorkspaceId = granted.Id, RoleId = UserRoleId });
            await db.SaveChangesAsync();
        }

        await using var ctx = As(assistant.Id, assistant.Email!);
        Assert.True((await ctx.Sender.Send(new SetUserEmailVerificationCommand(inScope.Id, null, true))).IsSuccess);
        Assert.Equal("Email.OverrideNotAllowed", (await ctx.Sender.Send(new SetUserEmailVerificationCommand(outOfScope.Id, null, true))).Error.Code);
        Assert.Equal("Users.TargetIsPlatformAdmin", (await ctx.Sender.Send(new SetUserEmailVerificationCommand(admin.Id, null, true))).Error.Code);
    }

    [Fact]
    public async Task An_ordinary_member_cannot_use_the_override()
    {
        var ws = await SeedWorkspaceAsync();
        var member = await SeedUserAsync(workspace: ws);
        var target = await SeedUserAsync(verified: false, workspace: ws);
        await using var ctx = As(member.Id, member.Email!);

        var result = await ctx.Sender.Send(new SetUserEmailVerificationCommand(target.Id, null, true));

        Assert.Equal("Email.OverrideNotAllowed", result.Error.Code);
    }

    // ── helpers ────────────────────────────────────────────────────────────

    /// <summary>Switches the S9 sign-in gate on or off: both the verification requirement and its own switch.</summary>
    private async Task SetGateAsync(bool on)
    {
        await using var db = SeedDb();
        var settings = await db.AppSettings.SingleAsync(x => x.Id == AppSettings.SingletonId);
        settings.RequireEmailVerification = on;
        settings.ForceEmailVerificationAtSignIn = on;
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task The_sign_in_gate_stays_off_until_its_own_switch_is_on_even_with_verification_required()
    {
        await using (var db = SeedDb())
        {
            var s = await db.AppSettings.SingleAsync(x => x.Id == AppSettings.SingletonId);
            s.RequireEmailVerification = true;   // the older restricted-actions gate only
            s.ForceEmailVerificationAtSignIn = false;
            await db.SaveChangesAsync();
        }
        try
        {
            var user = await SeedUserAsync(verified: false);
            await using var ctx = As(user.Id, user.Email!);

            Assert.True((await ctx.Sender.Send(new GetMyAddressesQuery())).IsSuccess);
            Assert.False((await ctx.Sender.Send(new GetMyPolicyQuery())).Value!.MustVerifyEmail);
        }
        finally
        {
            await SetGateAsync(false);
        }
    }

    private static async Task<string> RequestCodeAsync(TestContext ctx)
    {
        var result = await ctx.Sender.Send(new ResendEmailVerificationCommand());
        Assert.True(result.IsSuccess, result.Error.Message);
        return ctx.Get<CapturingEmailSender>().LastTemplate!.Variables["CODE"];
    }

    /// <summary>Moves the user's code rows into the past so the 60-second resend cooldown no longer applies.</summary>
    private async Task BackdateCodesAsync(Guid userId)
    {
        await using var db = SeedDb();
        await db.EmailVerificationTokens.Where(t => t.UserId == userId)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.CreatedAt, DateTimeOffset.UtcNow.AddMinutes(-5)));
    }

    private async Task<Workspace> SeedWorkspaceAsync()
    {
        var ws = new Workspace { Id = Guid.NewGuid(), Name = $"s9-{Uid()}", Kind = WorkspaceKind.Managed };
        await using var db = SeedDb();
        db.Workspaces.Add(ws);
        await db.SaveChangesAsync();
        return ws;
    }

    private async Task<User> SeedUserAsync(
        bool verified = true, bool platformAdmin = false, bool assistant = false,
        string? email = "default", string? username = null, Workspace? workspace = null)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id,
            Email = email == "default" ? $"s9-{Uid()}@test.local" : email,
            Username = username,
            FirstName = "S9",
            LastName = "User",
            PasswordHash = Hasher.Hash("Str0ng!Passw0rd#1"),
            IsPlatformAdmin = platformAdmin,
            IsAssistant = assistant,
            IsActive = true,
            EmailVerified = verified,
            Mfa = new MfaSettings { UserId = id },
            Notifications = new NotificationSettings { UserId = id },
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        var home = workspace ?? new Workspace { Id = Guid.NewGuid(), Name = $"home-{Uid()}", Kind = WorkspaceKind.Personal };
        if (workspace is null)
            db.Workspaces.Add(home);
        user.LastWorkspaceId = home.Id;
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = id, WorkspaceId = home.Id,
            RoleId = workspace is null ? AdminRoleId : UserRoleId,
            IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
        return user;
    }

    private sealed class PasswordHasherStub
    {
        private readonly Core.Infrastructure.Identity.PasswordHasher _inner = new();
        public string Hash(string password) => _inner.HashPassword(password);
    }
}
