using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Core.Application.Common.Options;
using Core.Application.Features.Auth.Commands.CancelMfaReset;
using Core.Application.Features.Auth.Commands.RequestMfaReset;
using Core.Application.Features.Auth.Commands.RunMfaResetCompletion;
using Core.Application.Features.Auth.Queries.GetMfaResetStatus;
using Core.Application.Features.Settings.Queries.GetAppSettings;
using Core.Domain.Identity;
using Core.Domain.Jobs;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Phase 8, lost-device path 2: the delayed self-service MFA reset by email. A public request emails a cancel link at once,
/// the reset is applied by the <c>MfaResetCompletion</c> job only after the delay, the owner can cancel before that, and every
/// refusal looks the same from outside.
/// </summary>
[Collection("Integration")]
public sealed class MfaSelfServiceResetTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private static readonly Regex TokenInEmail = new(@"[?&]token=([A-Za-z0-9_\-%]+)", RegexOptions.Compiled);

    // ── request ────────────────────────────────────────────────────────────

    /// <summary>An eligible request stores one pending row due after the default 24 h, emails the cancel link and leaves the MFA untouched.</summary>
    [Fact]
    public async Task Request_emails_a_cancel_link_and_schedules_the_reset_without_changing_anything()
    {
        var user = await SeedUserAsync(totp: true, recoveryCodes: 3);

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new RequestMfaResetCommand(user.Email));

        Assert.True(result.IsSuccess, result.Error?.Message);
        var sent = ctx.Get<CapturingEmailSender>();
        Assert.Equal(user.Email, sent.LastToEmail);
        Assert.Contains(sent.Bodies, b => b.Contains("/mfa-reset/cancel?token="));

        await using var db = SeedDb();
        var row = await db.MfaResetRequests.SingleAsync(r => r.UserId == user.Id);
        Assert.Equal(MfaResetRequestStatus.Pending, row.Status);
        Assert.InRange((row.CompletesAt - DateTimeOffset.UtcNow).TotalHours, 23.9, 24.1);
        Assert.NotNull(await db.ActivityLogs.FirstOrDefaultAsync(l => l.EntityId == user.Id && l.Action == "MfaResetRequested"));
        Assert.Equal(1, await db.UserNotifications.CountAsync(n => n.UserId == user.Id));   // the security alert
        // Nothing is removed at request time.
        var mfa = await db.Set<MfaSettings>().SingleAsync(m => m.UserId == user.Id);
        Assert.True(mfa.IsTotpMfaEnabled);
        Assert.Equal(3, await db.RecoveryCodes.CountAsync(c => c.UserId == user.Id));
    }

    /// <summary>The raw cancel token only ever exists in the email: the row keeps its hash.</summary>
    [Fact]
    public async Task The_cancel_token_is_stored_only_as_a_hash()
    {
        var user = await SeedUserAsync();
        var token = await RequestAsync(user);

        await using var db = SeedDb();
        var row = await db.MfaResetRequests.SingleAsync(r => r.UserId == user.Id);
        Assert.NotEqual(token, row.CancelTokenHash);
        Assert.DoesNotContain(token, row.CancelTokenHash);
    }

    /// <summary>The same answer, and no email, no row and no alert, for an unknown, inactive, unverified, MFA-less, email-less or platform-admin account.</summary>
    [Fact]
    public async Task Ineligible_accounts_get_the_same_success_and_nothing_is_sent()
    {
        var inactive = await SeedUserAsync(active: false);
        var unverified = await SeedUserAsync(verified: false);
        var noMfa = await SeedUserAsync(totp: false);
        var platformAdmin = await SeedUserAsync(platformAdmin: true);
        var usernameOnly = await SeedUserAsync(emailless: true);

        await using var ctx = AsAnon();
        foreach (var identifier in new[]
                 {
                     $"nobody-{Uid()}@test.local", $"nobody{Uid()}", inactive.Email!, unverified.Email!, noMfa.Email!,
                     platformAdmin.Email!, usernameOnly.Username!,
                 })
        {
            var result = await ctx.Sender.Send(new RequestMfaResetCommand(identifier));
            Assert.True(result.IsSuccess, identifier);
        }

        Assert.Null(ctx.Get<CapturingEmailSender>().LastToEmail);
        await using var db = SeedDb();
        var ids = new[] { inactive.Id, unverified.Id, noMfa.Id, platformAdmin.Id, usernameOnly.Id };
        Assert.Equal(0, await db.MfaResetRequests.CountAsync(r => ids.Contains(r.UserId)));
        Assert.Equal(0, await db.UserNotifications.CountAsync(n => ids.Contains(n.UserId)));
    }

    /// <summary>A second request while one is open is ignored: still success, still one row, no second email.</summary>
    [Fact]
    public async Task Only_one_request_per_user_can_be_open()
    {
        var user = await SeedUserAsync();
        await RequestAsync(user);

        await using var second = AsAnon();
        Assert.True((await second.Sender.Send(new RequestMfaResetCommand(user.Email))).IsSuccess);

        Assert.Null(second.Get<CapturingEmailSender>().LastToEmail);
        await using var db = SeedDb();
        Assert.Equal(1, await db.MfaResetRequests.CountAsync(r => r.UserId == user.Id));
    }

    /// <summary>The database itself refuses a second open request for one user, even past the application check.</summary>
    [Fact]
    public async Task The_database_refuses_a_second_open_request()
    {
        var user = await SeedUserAsync();
        await RequestAsync(user);

        await using var db = SeedDb();
        db.MfaResetRequests.Add(new MfaResetRequest
        {
            Id = Guid.NewGuid(), UserId = user.Id, CancelTokenHash = $"dup-{Uid()}", CompletesAt = DateTimeOffset.UtcNow.AddDays(1),
            CreatedAt = DateTimeOffset.UtcNow,
        });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    /// <summary>After the first is cancelled a new one may start, but only a few per day: the rest are ignored silently.</summary>
    [Fact]
    public async Task Requests_are_capped_per_day_even_after_cancelling()
    {
        var user = await SeedUserAsync();
        var max = new MfaResetOptions().MaxRequestsPerDay;
        for (var i = 0; i < max; i++)
        {
            var token = await RequestAsync(user);
            await using var cancel = AsAnon();
            Assert.True((await cancel.Sender.Send(new CancelMfaResetCommand(token))).IsSuccess);
        }

        await using var over = AsAnon();
        Assert.True((await over.Sender.Send(new RequestMfaResetCommand(user.Email))).IsSuccess);

        Assert.Null(over.Get<CapturingEmailSender>().LastToEmail);
        await using var db = SeedDb();
        Assert.Equal(max, await db.MfaResetRequests.CountAsync(r => r.UserId == user.Id));
    }

    /// <summary>While email is not active the request is refused for everybody (403 Feature.Disabled), and the public flag is off.</summary>
    [Fact]
    public async Task Request_is_refused_while_email_is_inactive_and_the_public_flag_follows()
    {
        var user = await SeedUserAsync();

        await using var off = AsAnonWithInactiveServices();
        var refused = await off.Sender.Send(new RequestMfaResetCommand(user.Email));
        Assert.False(refused.IsSuccess);
        Assert.Equal("Feature.Disabled", refused.Error.Code);
        Assert.False((await off.Sender.Send(new GetAppSettingsQuery())).Value!.MfaResetByEmail);

        await using var on = AsAnon();
        Assert.True((await on.Sender.Send(new GetAppSettingsQuery())).Value!.MfaResetByEmail);

        await using var db = SeedDb();
        Assert.Equal(0, await db.MfaResetRequests.CountAsync(r => r.UserId == user.Id));
    }

    /// <summary>If the notice cannot be sent the request is dropped: a reset must never run without the owner having been told.</summary>
    [Fact]
    public async Task A_failed_notice_cancels_the_request()
    {
        var user = await SeedUserAsync();

        await using var ctx = AsAnon();
        ctx.Get<CapturingEmailSender>().FailPlainSends = true;
        Assert.True((await ctx.Sender.Send(new RequestMfaResetCommand(user.Email))).IsSuccess);

        await using var db = SeedDb();
        var row = await db.MfaResetRequests.SingleAsync(r => r.UserId == user.Id);
        Assert.Equal(MfaResetRequestStatus.Cancelled, row.Status);
        Assert.Equal("email-failed", row.ResolvedReason);
        Assert.Null(await db.ActivityLogs.FirstOrDefaultAsync(l => l.EntityId == user.Id && l.Action == "MfaResetRequested"));
    }

    /// <summary>The configured delay is clamped to 24-72 hours so a typo can never shorten the owner's window to cancel.</summary>
    [Theory]
    [InlineData(0, 24)]
    [InlineData(1, 24)]
    [InlineData(24, 24)]
    [InlineData(48, 48)]
    [InlineData(72, 72)]
    [InlineData(500, 72)]
    public void The_delay_is_clamped_to_24_to_72_hours(int configured, int expectedHours)
    {
        var options = new MfaResetOptions { DelayHours = configured };

        Assert.Equal(TimeSpan.FromHours(expectedHours), options.Delay);
    }

    // ── cancel + status ────────────────────────────────────────────────────

    /// <summary>The owner cancels with the emailed token: status becomes Cancelled, a security alert and an activity row follow, and the job never applies it.</summary>
    [Fact]
    public async Task The_owner_can_cancel_and_the_job_then_never_applies_it()
    {
        var user = await SeedUserAsync(totp: true, recoveryCodes: 2);
        var token = await RequestAsync(user);

        await using var ctx = AsAnon();
        var cancel = await ctx.Sender.Send(new CancelMfaResetCommand(token));
        Assert.True(cancel.IsSuccess, cancel.Error?.Message);

        await using (var db = SeedDb())
        {
            var row = await db.MfaResetRequests.SingleAsync(r => r.UserId == user.Id);
            Assert.Equal(MfaResetRequestStatus.Cancelled, row.Status);
            Assert.Equal("cancelled-by-owner", row.ResolvedReason);
            Assert.NotNull(await db.ActivityLogs.FirstOrDefaultAsync(l => l.EntityId == user.Id && l.Action == "MfaResetCancelled"));
            Assert.Equal(2, await db.UserNotifications.CountAsync(n => n.UserId == user.Id));   // requested + cancelled
            await db.MfaResetRequests.Where(r => r.UserId == user.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.CompletesAt, DateTimeOffset.UtcNow.AddMinutes(-5)));
        }

        await using var job = AsAnon();
        await job.Sender.Send(new RunMfaResetCompletionCommand());

        await using var after = SeedDb();
        Assert.True((await after.Set<MfaSettings>().SingleAsync(m => m.UserId == user.Id)).IsTotpMfaEnabled);
        Assert.Equal(2, await after.RecoveryCodes.CountAsync(c => c.UserId == user.Id));
        Assert.Equal(MfaResetRequestStatus.Cancelled, (await after.MfaResetRequests.SingleAsync(r => r.UserId == user.Id)).Status);
    }

    /// <summary>Cancelling twice is a success and does not send a second alert; an unknown token is the same 401 for everyone.</summary>
    [Fact]
    public async Task Cancelling_twice_succeeds_quietly_and_an_unknown_token_is_401()
    {
        var user = await SeedUserAsync();
        var token = await RequestAsync(user);

        await using var ctx = AsAnon();
        Assert.True((await ctx.Sender.Send(new CancelMfaResetCommand(token))).IsSuccess);
        Assert.True((await ctx.Sender.Send(new CancelMfaResetCommand(token))).IsSuccess);

        var unknown = await ctx.Sender.Send(new CancelMfaResetCommand("not-a-real-token"));
        Assert.False(unknown.IsSuccess);
        Assert.Equal("MfaReset.InvalidToken", unknown.Error.Code);

        await using var db = SeedDb();
        Assert.Equal(1, await db.ActivityLogs.CountAsync(l => l.EntityId == user.Id && l.Action == "MfaResetCancelled"));
        Assert.Equal(2, await db.UserNotifications.CountAsync(n => n.UserId == user.Id));
    }

    /// <summary>The status lookup reports Pending then Cancelled and answers an unknown token with the same 401.</summary>
    [Fact]
    public async Task Status_reports_the_request_by_its_token()
    {
        var user = await SeedUserAsync();
        var token = await RequestAsync(user);

        await using var ctx = AsAnon();
        var pending = await ctx.Sender.Send(new GetMfaResetStatusQuery(token));
        Assert.True(pending.IsSuccess, pending.Error?.Message);
        Assert.Equal("Pending", pending.Value!.Status);
        Assert.True(pending.Value.CanCancel);
        Assert.Null(pending.Value.ResolvedAt);

        await ctx.Sender.Send(new CancelMfaResetCommand(token));
        var cancelled = await ctx.Sender.Send(new GetMfaResetStatusQuery(token));
        Assert.Equal("Cancelled", cancelled.Value!.Status);
        Assert.False(cancelled.Value.CanCancel);
        Assert.NotNull(cancelled.Value.ResolvedAt);

        var unknown = await ctx.Sender.Send(new GetMfaResetStatusQuery("nope"));
        Assert.Equal("MfaReset.InvalidToken", unknown.Error.Code);
    }

    /// <summary>Cancel and status stay available while email is inactive: a pending reset can always be stopped.</summary>
    [Fact]
    public async Task Cancel_and_status_are_not_capability_gated()
    {
        var user = await SeedUserAsync();
        var token = await RequestAsync(user);

        await using var ctx = AsAnonWithInactiveServices();
        Assert.True((await ctx.Sender.Send(new GetMfaResetStatusQuery(token))).IsSuccess);
        Assert.True((await ctx.Sender.Send(new CancelMfaResetCommand(token))).IsSuccess);
    }

    /// <summary>Once the reset has taken effect it can no longer be cancelled (409).</summary>
    [Fact]
    public async Task Cancelling_after_completion_is_a_conflict()
    {
        var user = await SeedUserAsync(totp: true);
        var token = await RequestAsync(user);
        await MakeDueAsync(user.Id);
        await using (var job = AsAnon())
            await job.Sender.Send(new RunMfaResetCompletionCommand());

        await using var ctx = AsAnon();
        var late = await ctx.Sender.Send(new CancelMfaResetCommand(token));

        Assert.False(late.IsSuccess);
        Assert.Equal("MfaReset.AlreadyCompleted", late.Error.Code);
        Assert.Equal("Completed", (await ctx.Sender.Send(new GetMfaResetStatusQuery(token))).Value!.Status);
    }

    // ── the completion job ─────────────────────────────────────────────────

    /// <summary>Before the delay has passed the job leaves the request, the methods and the sessions alone.</summary>
    [Fact]
    public async Task The_job_does_not_touch_a_request_that_is_not_due()
    {
        var user = await SeedUserAsync(totp: true, recoveryCodes: 2);
        await SeedSessionAsync(user.Id);
        await RequestAsync(user);

        await using var job = AsAnon();
        var result = await job.Sender.Send(new RunMfaResetCompletionCommand());
        Assert.True(result.IsSuccess, result.Error?.Message);

        await using var db = SeedDb();
        Assert.Equal(MfaResetRequestStatus.Pending, (await db.MfaResetRequests.SingleAsync(r => r.UserId == user.Id)).Status);
        Assert.True((await db.Set<MfaSettings>().SingleAsync(m => m.UserId == user.Id)).IsTotpMfaEnabled);
        Assert.Equal(2, await db.RecoveryCodes.CountAsync(c => c.UserId == user.Id));
        Assert.Null((await db.RefreshTokens.SingleAsync(t => t.UserId == user.Id)).RevokedAt);
    }

    /// <summary>A due request clears every method and recovery code, revokes every session, logs it and alerts the owner.</summary>
    [Fact]
    public async Task The_job_applies_a_due_reset_completely()
    {
        var user = await SeedUserAsync(totp: true, recoveryCodes: 3, email2fa: true, sms2fa: true);
        await SeedSessionAsync(user.Id);
        await SeedSessionAsync(user.Id);
        await RequestAsync(user);
        await MakeDueAsync(user.Id);

        await using var job = AsAnon();
        var result = await job.Sender.Send(new RunMfaResetCompletionCommand());
        Assert.True(result.IsSuccess, result.Error?.Message);

        await using var db = SeedDb();
        var mfa = await db.Set<MfaSettings>().SingleAsync(m => m.UserId == user.Id);
        Assert.False(mfa.IsTotpMfaEnabled);
        Assert.Null(mfa.TotpSecretEncrypted);
        Assert.False(mfa.IsEmailMfaEnabled);
        Assert.False(mfa.IsSmsMfaEnabled);
        Assert.False(mfa.IsWhatsAppMfaEnabled);
        Assert.False(mfa.IsPushMfaEnabled);
        Assert.Equal(0, await db.RecoveryCodes.CountAsync(c => c.UserId == user.Id));
        Assert.All(await db.RefreshTokens.Where(t => t.UserId == user.Id).ToListAsync(), t => Assert.NotNull(t.RevokedAt));

        var row = await db.MfaResetRequests.SingleAsync(r => r.UserId == user.Id);
        Assert.Equal(MfaResetRequestStatus.Completed, row.Status);
        Assert.Equal("completed", row.ResolvedReason);
        Assert.NotNull(row.ResolvedAt);
        Assert.Null(row.LockedUntil);
        Assert.Equal(1, await db.ActivityLogs.CountAsync(l => l.EntityId == user.Id && l.Action == "MfaResetCompleted"));
        Assert.Equal(2, await db.UserNotifications.CountAsync(n => n.UserId == user.Id));   // requested + completed
    }

    /// <summary>Running the job again changes nothing: no second activity row, no second alert, and a method enabled afterwards survives.</summary>
    [Fact]
    public async Task The_job_is_idempotent()
    {
        var user = await SeedUserAsync(totp: true);
        await RequestAsync(user);
        await MakeDueAsync(user.Id);
        await using (var first = AsAnon())
            await first.Sender.Send(new RunMfaResetCompletionCommand());

        // The user signs in with their password and sets TOTP up again; a late second run must not wipe it.
        await using (var db = SeedDb())
            await db.Set<MfaSettings>().Where(m => m.UserId == user.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsTotpMfaEnabled, true));

        await using (var second = AsAnon())
            Assert.True((await second.Sender.Send(new RunMfaResetCompletionCommand())).IsSuccess);

        await using var after = SeedDb();
        Assert.True((await after.Set<MfaSettings>().SingleAsync(m => m.UserId == user.Id)).IsTotpMfaEnabled);
        Assert.Equal(1, await after.ActivityLogs.CountAsync(l => l.EntityId == user.Id && l.Action == "MfaResetCompleted"));
        Assert.Equal(2, await after.UserNotifications.CountAsync(n => n.UserId == user.Id));
    }

    /// <summary>Two workers running at the same moment apply the reset once: one claims it, the other skips it.</summary>
    [Fact]
    public async Task Two_concurrent_runs_apply_the_reset_exactly_once()
    {
        var user = await SeedUserAsync(totp: true, recoveryCodes: 2);
        await RequestAsync(user);
        await MakeDueAsync(user.Id);

        await using var a = AsAnon();
        await using var b = AsAnon();
        var results = await Task.WhenAll(
            a.Sender.Send(new RunMfaResetCompletionCommand()),
            b.Sender.Send(new RunMfaResetCompletionCommand()));

        Assert.All(results, r => Assert.True(r.IsSuccess, r.Error?.Message));
        await using var db = SeedDb();
        Assert.Equal(1, await db.ActivityLogs.CountAsync(l => l.EntityId == user.Id && l.Action == "MfaResetCompleted"));
        Assert.Equal(2, await db.UserNotifications.CountAsync(n => n.UserId == user.Id));
        Assert.Equal(MfaResetRequestStatus.Completed, (await db.MfaResetRequests.SingleAsync(r => r.UserId == user.Id)).Status);
    }

    /// <summary>A request whose worker crashed (Processing, lease expired) is picked up again and finished; a live lease is respected.</summary>
    [Fact]
    public async Task A_crashed_claim_is_retried_after_its_lease_expires_but_a_live_one_is_not()
    {
        var user = await SeedUserAsync(totp: true);
        await RequestAsync(user);
        await MakeDueAsync(user.Id);
        await SetProcessingAsync(user.Id, leaseUntil: DateTimeOffset.UtcNow.AddMinutes(5));

        await using (var live = AsAnon())
            await live.Sender.Send(new RunMfaResetCompletionCommand());
        await using (var db = SeedDb())
        {
            Assert.True((await db.Set<MfaSettings>().SingleAsync(m => m.UserId == user.Id)).IsTotpMfaEnabled);
            Assert.Equal(MfaResetRequestStatus.Processing, (await db.MfaResetRequests.SingleAsync(r => r.UserId == user.Id)).Status);
        }

        await SetProcessingAsync(user.Id, leaseUntil: DateTimeOffset.UtcNow.AddMinutes(-1));
        await using (var expired = AsAnon())
            await expired.Sender.Send(new RunMfaResetCompletionCommand());

        await using var after = SeedDb();
        Assert.False((await after.Set<MfaSettings>().SingleAsync(m => m.UserId == user.Id)).IsTotpMfaEnabled);
        Assert.Equal(MfaResetRequestStatus.Completed, (await after.MfaResetRequests.SingleAsync(r => r.UserId == user.Id)).Status);
    }

    /// <summary>A request cannot be cancelled once the job has claimed it (Processing): 409, and the reset proceeds.</summary>
    [Fact]
    public async Task A_claimed_request_can_no_longer_be_cancelled()
    {
        var user = await SeedUserAsync(totp: true);
        var token = await RequestAsync(user);
        await MakeDueAsync(user.Id);
        await SetProcessingAsync(user.Id, leaseUntil: DateTimeOffset.UtcNow.AddMinutes(5));

        await using var ctx = AsAnon();
        var cancel = await ctx.Sender.Send(new CancelMfaResetCommand(token));

        Assert.False(cancel.IsSuccess);
        Assert.Equal("MfaReset.AlreadyCompleted", cancel.Error.Code);
        Assert.False((await ctx.Sender.Send(new GetMfaResetStatusQuery(token))).Value!.CanCancel);
    }

    /// <summary>An account that became a platform admin or was deactivated while waiting is dropped, never reset.</summary>
    [Fact]
    public async Task The_job_drops_a_request_whose_account_is_no_longer_eligible()
    {
        var promoted = await SeedUserAsync(totp: true);
        var deactivated = await SeedUserAsync(totp: true);
        await RequestAsync(promoted);
        await RequestAsync(deactivated);
        await MakeDueAsync(promoted.Id);
        await MakeDueAsync(deactivated.Id);
        await using (var db = SeedDb())
        {
            await db.Users.Where(u => u.Id == promoted.Id).ExecuteUpdateAsync(s => s.SetProperty(u => u.IsPlatformAdmin, true));
            await db.Users.Where(u => u.Id == deactivated.Id).ExecuteUpdateAsync(s => s.SetProperty(u => u.IsActive, false));
        }

        await using var job = AsAnon();
        Assert.True((await job.Sender.Send(new RunMfaResetCompletionCommand())).IsSuccess);

        await using var after = SeedDb();
        foreach (var id in new[] { promoted.Id, deactivated.Id })
        {
            var row = await after.MfaResetRequests.SingleAsync(r => r.UserId == id);
            Assert.Equal(MfaResetRequestStatus.Cancelled, row.Status);
            Assert.Equal("not-eligible", row.ResolvedReason);
            Assert.True((await after.Set<MfaSettings>().SingleAsync(m => m.UserId == id)).IsTotpMfaEnabled);
        }
    }

    /// <summary>Old finished requests are purged by the same job once past the retention window; open ones never are.</summary>
    [Fact]
    public async Task The_job_purges_old_finished_requests()
    {
        var old = await SeedUserAsync();
        var open = await SeedUserAsync();
        var oldToken = await RequestAsync(old);
        await RequestAsync(open);
        await using (var c = AsAnon())
            await c.Sender.Send(new CancelMfaResetCommand(oldToken));
        await using (var db = SeedDb())
            await db.MfaResetRequests.Where(r => r.UserId == old.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.ResolvedAt, DateTimeOffset.UtcNow.AddDays(-(new MfaResetOptions().RetentionDays + 1))));

        await using var job = AsAnon();
        await job.Sender.Send(new RunMfaResetCompletionCommand());

        await using var after = SeedDb();
        Assert.Equal(0, await after.MfaResetRequests.CountAsync(r => r.UserId == old.Id));
        Assert.Equal(1, await after.MfaResetRequests.CountAsync(r => r.UserId == open.Id));
    }

    /// <summary>The job is a seeded, enabled, every-minute definition with the stable id ...1950 and the Hangfire entry points know its key.</summary>
    [Fact]
    public async Task The_completion_job_definition_is_seeded_with_a_stable_id()
    {
        await using var db = SeedDb();

        var definition = await db.JobDefinitions.SingleAsync(d => d.Key == "MfaResetCompletion");

        Assert.Equal(JobDefinition.MfaResetCompletionId, definition.Id);
        Assert.Equal(Guid.Parse("00000000-0000-0000-0000-000000001950"), definition.Id);
        Assert.True(definition.IsEnabled);
        Assert.Equal("* * * * *", definition.CronExpression);
    }

    // ── helpers ────────────────────────────────────────────────────────────

    /// <summary>Requests the reset through the public command and returns the raw cancel token read from the captured email.</summary>
    private async Task<string> RequestAsync(User user)
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new RequestMfaResetCommand(user.Email ?? user.Username));
        Assert.True(result.IsSuccess, result.Error?.Message);

        var body = ctx.Get<CapturingEmailSender>().Bodies.FirstOrDefault(b => b.Contains("/mfa-reset/cancel?token="));
        Assert.NotNull(body);
        var match = TokenInEmail.Match(body!);
        Assert.True(match.Success, "no cancel link in the email");
        return Uri.UnescapeDataString(match.Groups[1].Value);
    }

    private async Task MakeDueAsync(Guid userId)
    {
        await using var db = SeedDb();
        await db.MfaResetRequests.Where(r => r.UserId == userId && (r.Status == MfaResetRequestStatus.Pending || r.Status == MfaResetRequestStatus.Processing))
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.CompletesAt, DateTimeOffset.UtcNow.AddMinutes(-5)));
    }

    private async Task SetProcessingAsync(Guid userId, DateTimeOffset leaseUntil)
    {
        await using var db = SeedDb();
        await db.MfaResetRequests.Where(r => r.UserId == userId && (r.Status == MfaResetRequestStatus.Pending || r.Status == MfaResetRequestStatus.Processing))
            .ExecuteUpdateAsync(s => s
                .SetProperty(r => r.Status, MfaResetRequestStatus.Processing)
                .SetProperty(r => r.LockedUntil, (DateTimeOffset?)leaseUntil));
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
        bool totp = true, int recoveryCodes = 0, bool verified = true, bool platformAdmin = false, bool active = true,
        bool emailless = false, bool email2fa = false, bool sms2fa = false)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id,
            Email = emailless ? null : $"p8b-{Uid()}@test.local",
            Username = emailless ? $"p8b{Uid()}" : null,
            FirstName = "P8B",
            LastName = "User",
            PasswordHash = "x",
            IsPlatformAdmin = platformAdmin,
            IsActive = active,
            EmailVerified = verified,
            Mfa = new MfaSettings
            {
                UserId = id,
                IsTotpMfaEnabled = totp,
                TotpSecretEncrypted = totp ? "secret" : null,
                IsEmailMfaEnabled = email2fa,
                IsSmsMfaEnabled = sms2fa,
            },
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
        for (var i = 0; i < recoveryCodes; i++)
            db.RecoveryCodes.Add(new RecoveryCode { Id = Guid.NewGuid(), UserId = id, CodeHash = $"rc-{Guid.NewGuid():N}" });
        await db.SaveChangesAsync();
        return user;
    }
}
