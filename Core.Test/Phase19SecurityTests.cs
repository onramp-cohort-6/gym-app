using System.Security.Cryptography;
using System.Text;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Limits;
using Microsoft.Extensions.DependencyInjection;
using Core.Application.Common.Validation;
using Core.Application.Features.Auth.Commands.Logout;
using Core.Application.Features.Auth.Commands.Refresh;
using Core.Application.Features.Auth.Queries.Login;
using Core.Domain.Identity;
using Core.Infrastructure.Identity;
using Core.Test.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Core.Test;

/// <summary>
/// Plan.md Phase 19 (security checkup): refresh-token reuse handling (revocation reason and rotation grace window),
/// the new-device login alert, atomic one-time-code attempt reservation, and the shared link rule.
/// HTTP-level checks of the same phase are in <see cref="Phase19SecurityHttpTests"/>.
/// </summary>
[Collection("Integration")]
public sealed class Phase19SecurityTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private const string KnownPassword = "Str0ng!Passw0rd#1";
    private const string Chrome = "Mozilla/5.0 (Windows NT 10.0) Chrome/120.0.0.0";
    private const string Curl = "curl/8.5.0";
    private static readonly PasswordHasher StaticPasswordHasher = new();

    private static string Sha256(string input) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(input)));

    private async Task<User> SeedUserAsync()
    {
        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            Email = $"p19-{Uid()}@test.local",
            FirstName = "P19",
            PasswordHash = StaticPasswordHasher.HashPassword(KnownPassword),
            IsActive = true,
            EmailVerified = true,
            Mfa = new MfaSettings { UserId = userId },
            Notifications = new NotificationSettings { UserId = userId }
        };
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

    /// <summary>Seeds one refresh-token row (its own session) for the user and returns the plain token.</summary>
    private async Task<string> SeedTokenAsync(
        User user, string? userAgent = null, DateTimeOffset? revokedAt = null,
        RefreshTokenRevokedReason? reason = null, DateTimeOffset? createdAt = null)
    {
        var plain = $"tok-{Uid()}-{Uid()}";
        await using var db = SeedDb();
        var workspaceId = await db.WorkspaceMemberships.Where(m => m.UserId == user.Id).Select(m => m.WorkspaceId).FirstAsync();
        db.RefreshTokens.Add(new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            SessionId = Guid.NewGuid(),
            CurrentWorkspaceId = workspaceId,
            TokenHash = Sha256(plain),
            UserAgent = userAgent,
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(30),
            RevokedAt = revokedAt,
            RevokedReason = reason,
            CreatedAt = createdAt ?? DateTimeOffset.UtcNow,
            CreatedBy = "system"
        });
        await db.SaveChangesAsync();
        return plain;
    }

    private async Task<bool> RefreshWorksAsync(string token)
    {
        await using var ctx = AsAnon();
        return (await ctx.Sender.Send(new RefreshCommand(token))).IsSuccess;
    }

    // ── Refresh reuse: reason + grace window ──────────────────────────────────

    /// <summary>
    /// Replaying a token that the user's own logout revoked is a plain 401: it is not a theft signal, so the user's
    /// other sessions must stay signed in (before this change any replay revoked every session).
    /// </summary>
    [Fact]
    public async Task Replaying_a_logged_out_token_is_a_plain_401_and_keeps_other_sessions()
    {
        var user = await SeedUserAsync();
        var tokenA = await SeedTokenAsync(user);
        var tokenB = await SeedTokenAsync(user);

        await using (var ctx = AsAnon())
            Assert.True((await ctx.Sender.Send(new LogoutCommand(tokenA))).IsSuccess);

        await using (var db = SeedDb())
        {
            var row = await db.RefreshTokens.SingleAsync(t => t.TokenHash == Sha256(tokenA));
            Assert.Equal(RefreshTokenRevokedReason.UserRevoked, row.RevokedReason);
            // Even replayed long after the logout, a user-revoked token never cascades.
            row.RevokedAt = DateTimeOffset.UtcNow.AddMinutes(-30);
            await db.SaveChangesAsync();
        }

        await using var replay = AsAnon();
        var result = await replay.Sender.Send(new RefreshCommand(tokenA));
        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.InvalidRefreshToken", result.Error.Code);
        Assert.True(await RefreshWorksAsync(tokenB), "the other session must survive");
    }

    /// <summary>
    /// A rotated token replayed immediately (a lost response, a double-click, two tabs) is a 401 without the breach
    /// cascade or an alert; the other session keeps working.
    /// </summary>
    [Fact]
    public async Task Replaying_a_just_rotated_token_inside_the_grace_window_does_not_cascade()
    {
        var user = await SeedUserAsync();
        var tokenA = await SeedTokenAsync(user);
        var tokenB = await SeedTokenAsync(user);

        Assert.True(await RefreshWorksAsync(tokenA));

        await using (var db = SeedDb())
        {
            var row = await db.RefreshTokens.SingleAsync(t => t.TokenHash == Sha256(tokenA));
            Assert.Equal(RefreshTokenRevokedReason.RotatedOut, row.RevokedReason);
        }

        await using var replay = AsAnon();
        var result = await replay.Sender.Send(new RefreshCommand(tokenA));
        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.InvalidRefreshToken", result.Error.Code);

        Assert.True(await RefreshWorksAsync(tokenB), "no cascade inside the grace window");
        await using var check = SeedDb();
        Assert.False(await check.UserNotifications.AnyAsync(n => n.UserId == user.Id), "no breach alert inside the grace window");
    }

    /// <summary>
    /// A rotated token replayed well after the grace window is the stolen-token signal: every session of the user is
    /// revoked and the breach is logged.
    /// </summary>
    [Fact]
    public async Task Replaying_a_rotated_token_after_the_grace_window_cascades()
    {
        var user = await SeedUserAsync();
        var tokenA = await SeedTokenAsync(user);
        var tokenB = await SeedTokenAsync(user);
        Assert.True(await RefreshWorksAsync(tokenA));

        await using (var db = SeedDb())
            await db.RefreshTokens.Where(t => t.TokenHash == Sha256(tokenA))
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, DateTimeOffset.UtcNow.AddMinutes(-5)));

        await using var replay = AsAnon();
        Assert.False((await replay.Sender.Send(new RefreshCommand(tokenA))).IsSuccess);

        Assert.False(await RefreshWorksAsync(tokenB), "the cascade revokes every session");
        await using var check = SeedDb();
        var cascaded = await check.RefreshTokens.Where(t => t.UserId == user.Id && t.TokenHash == Sha256(tokenB)).SingleAsync();
        Assert.Equal(RefreshTokenRevokedReason.BreachCascade, cascaded.RevokedReason);
        Assert.True(await check.UserNotifications.AnyAsync(n => n.UserId == user.Id), "the user is told about the breach");
    }

    /// <summary>
    /// Rows revoked before the reason column existed have a null reason and are read as "rotated out" (the old,
    /// strict behaviour), so history never silently loses the breach signal.
    /// </summary>
    [Fact]
    public async Task A_null_revocation_reason_is_treated_as_rotated_out()
    {
        var user = await SeedUserAsync();
        var legacy = await SeedTokenAsync(user, revokedAt: DateTimeOffset.UtcNow.AddMinutes(-5), reason: null);
        var other = await SeedTokenAsync(user);

        await using var replay = AsAnon();
        Assert.False((await replay.Sender.Send(new RefreshCommand(legacy))).IsSuccess);
        Assert.False(await RefreshWorksAsync(other));
    }

    // ── New-device login alert ────────────────────────────────────────────────

    private static SessionRotationSample Sample(string? ua) => new(Guid.Empty, "10.0.0.1", ua, DateTimeOffset.UtcNow.AddHours(-1));

    /// <summary>The pure rule: a new client family is new; a version bump, no history, no client string are not.</summary>
    [Fact]
    public void New_device_rule_flags_only_an_unseen_client_family()
    {
        var history = new[] { Sample(Chrome) };

        Assert.True(NewDeviceLoginRule.IsNewDevice(history, Curl));
        Assert.False(NewDeviceLoginRule.IsNewDevice(history, "Mozilla/5.0 (Windows NT 10.0) Chrome/121.0.0.0"));
        Assert.False(NewDeviceLoginRule.IsNewDevice([], Curl));
        Assert.False(NewDeviceLoginRule.IsNewDevice([Sample(null)], Curl));
        Assert.False(NewDeviceLoginRule.IsNewDevice(history, null));
        Assert.False(NewDeviceLoginRule.IsNewDevice(history, "  "));
    }

    /// <summary>A sign-in from a client family the account never used signs in normally, logs one row and notifies once.</summary>
    [Fact]
    public async Task Login_from_a_new_client_family_alerts_once_and_still_succeeds()
    {
        var user = await SeedUserAsync();
        await SeedTokenAsync(user, userAgent: Chrome, createdAt: DateTimeOffset.UtcNow.AddHours(-2));

        await using var ctx = AsAnon();
        ((TestCurrentUserService)ctx.Get<ICurrentUserService>()).UserAgent = Curl;
        var login = await ctx.Sender.Send(new LoginQuery(user.Email, KnownPassword));

        Assert.True(login.IsSuccess, login.IsSuccess ? "" : login.Error.Message);
        await using var db = SeedDb();
        Assert.Equal(1, await db.ActivityLogs.CountAsync(a => a.UserId == user.Id && a.Action == "NewDeviceLogin"));
        Assert.Equal(1, await db.UserNotifications.CountAsync(n => n.UserId == user.Id));
    }

    /// <summary>The same client family, the account's very first sign-in and a sign-in with no client string never alert.</summary>
    [Fact]
    public async Task Login_from_a_known_family_or_with_no_history_or_no_client_string_does_not_alert()
    {
        var known = await SeedUserAsync();
        await SeedTokenAsync(known, userAgent: Chrome, createdAt: DateTimeOffset.UtcNow.AddHours(-2));
        await using (var ctx = AsAnon())
        {
            ((TestCurrentUserService)ctx.Get<ICurrentUserService>()).UserAgent = "Mozilla/5.0 (Windows NT 11.0) Chrome/125.0.0.0";
            Assert.True((await ctx.Sender.Send(new LoginQuery(known.Email, KnownPassword))).IsSuccess);
        }

        var first = await SeedUserAsync();
        await using (var ctx = AsAnon())
        {
            ((TestCurrentUserService)ctx.Get<ICurrentUserService>()).UserAgent = Curl;
            Assert.True((await ctx.Sender.Send(new LoginQuery(first.Email, KnownPassword))).IsSuccess);
        }

        var noUa = await SeedUserAsync();
        await SeedTokenAsync(noUa, userAgent: Chrome, createdAt: DateTimeOffset.UtcNow.AddHours(-2));
        await using (var ctx = AsAnon())
            Assert.True((await ctx.Sender.Send(new LoginQuery(noUa.Email, KnownPassword))).IsSuccess);

        await using var db = SeedDb();
        var ids = new[] { known.Id, first.Id, noUa.Id };
        Assert.False(await db.ActivityLogs.AnyAsync(a => ids.Contains(a.UserId!.Value) && a.Action == "NewDeviceLogin"));
        Assert.False(await db.UserNotifications.AnyAsync(n => ids.Contains(n.UserId)));
    }

    // ── Atomic one-time-code attempts ─────────────────────────────────────────

    /// <summary>
    /// Twenty parallel guesses against one code consume exactly <see cref="EmailVerificationToken.MaxCodeAttempts"/>
    /// attempts (no lost update lets extra guesses through) and the code is burned at the cap.
    /// </summary>
    [Fact]
    public async Task Parallel_guesses_cannot_exceed_the_attempt_budget_and_burn_the_code()
    {
        var user = await SeedUserAsync();
        var codeId = Guid.NewGuid();
        await using (var db = SeedDb())
        {
            db.EmailVerificationTokens.Add(new EmailVerificationToken
            {
                Id = codeId, UserId = user.Id, TokenHash = Sha256("x"), IsCode = true,
                ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(15), CreatedAt = DateTimeOffset.UtcNow, CreatedBy = "system"
            });
            await db.SaveChangesAsync();
        }

        var results = await Task.WhenAll(Enumerable.Range(0, 20).Select(async _ =>
        {
            await using var ctx = AsAnon();
            return await ctx.Get<IEmailVerificationTokenRepository>()
                .TryReserveAttemptAsync(codeId, EmailVerificationToken.MaxCodeAttempts);
        }));

        Assert.Equal(EmailVerificationToken.MaxCodeAttempts, results.Count(r => r));
        await using var check = SeedDb();
        var row = await check.EmailVerificationTokens.SingleAsync(t => t.Id == codeId);
        Assert.Equal(EmailVerificationToken.MaxCodeAttempts, row.FailedAttempts);

        // Reserving a guess does not burn the code (the last allowed guess may still be the right one); a WRONG last
        // guess does, through BurnIfExhaustedAsync.
        Assert.Null(row.ConsumedAt);
        await using var burn = AsAnon();
        await burn.Get<IEmailVerificationTokenRepository>().BurnIfExhaustedAsync(codeId, EmailVerificationToken.MaxCodeAttempts);
        await using var after = SeedDb();
        Assert.NotNull((await after.EmailVerificationTokens.SingleAsync(t => t.Id == codeId)).ConsumedAt);
    }

    /// <summary>
    /// A correct code is spent by exactly one of many parallel submissions (the conditional UPDATE decides), for each of
    /// the three one-time-code tables.
    /// </summary>
    [Fact]
    public async Task A_one_time_code_is_consumed_by_exactly_one_of_many_parallel_submissions()
    {
        var user = await SeedUserAsync();
        var emailCode = Guid.NewGuid();
        var resetCode = Guid.NewGuid();
        var phoneCode = Guid.NewGuid();
        var phoneId = Guid.NewGuid();
        await using (var db = SeedDb())
        {
            db.EmailVerificationTokens.Add(new EmailVerificationToken
            {
                Id = emailCode, UserId = user.Id, TokenHash = Sha256("e"), IsCode = true,
                ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(15), CreatedAt = DateTimeOffset.UtcNow, CreatedBy = "system"
            });
            db.PasswordResetCodes.Add(new PasswordResetCode
            {
                Id = resetCode, UserId = user.Id, CodeHash = Sha256("r"),
                ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(15), CreatedAt = DateTimeOffset.UtcNow, CreatedBy = "system"
            });
            db.PhoneNumbers.Add(new PhoneNumber { Id = phoneId, UserId = user.Id, Number = "5551234", DialCode = "+1" });
            db.PhoneVerificationCodes.Add(new PhoneVerificationCode
            {
                Id = phoneCode, PhoneNumberId = phoneId, UserId = user.Id, CodeHash = Sha256("p"),
                ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(15), CreatedAt = DateTimeOffset.UtcNow, CreatedBy = "system"
            });
            await db.SaveChangesAsync();
        }

        async Task<int> WinnersAsync(Func<TestContext, Task<bool>> consume)
        {
            var results = await Task.WhenAll(Enumerable.Range(0, 12).Select(async _ =>
            {
                await using var ctx = AsAnon();
                return await consume(ctx);
            }));
            return results.Count(r => r);
        }

        Assert.Equal(1, await WinnersAsync(c => c.Get<IEmailVerificationTokenRepository>().TryConsumeAsync(emailCode)));
        Assert.Equal(1, await WinnersAsync(c => c.Get<IPasswordResetCodeRepository>().TryConsumeAsync(resetCode)));
        Assert.Equal(1, await WinnersAsync(c => c.Get<IPhoneVerificationCodeRepository>().TryConsumeAsync(phoneCode)));
    }

    // ── Atomic wrong-password counter ─────────────────────────────────────────

    /// <summary>Ten wrong passwords sent in parallel are all counted, so the account locks (a tracked read-modify-write loses increments).</summary>
    [Fact]
    public async Task Parallel_wrong_passwords_are_all_counted_and_lock_the_account()
    {
        var user = await SeedUserAsync();

        await Task.WhenAll(Enumerable.Range(0, User.MaxFailedLogins).Select(async _ =>
        {
            await using var ctx = AsAnon();
            var result = await ctx.Sender.Send(new LoginQuery(user.Email!, "Wr0ng!Passw0rd#9"));
            Assert.Equal("Auth.InvalidCredentials", result.Error.Code);
        }));

        await using var db = SeedDb();
        var row = await db.Users.AsNoTracking().SingleAsync(u => u.Id == user.Id);
        Assert.True(row.LockedUntil > DateTimeOffset.UtcNow);
        Assert.Equal(0, row.FailedLoginCount);
    }

    /// <summary>Fewer wrong passwords than the cap are counted exactly, in parallel, without locking.</summary>
    [Fact]
    public async Task Parallel_wrong_passwords_below_the_cap_are_counted_exactly()
    {
        var user = await SeedUserAsync();

        await Task.WhenAll(Enumerable.Range(0, 6).Select(async _ =>
        {
            await using var ctx = AsAnon();
            await ctx.Sender.Send(new LoginQuery(user.Email!, "Wr0ng!Passw0rd#9"));
        }));

        await using var db = SeedDb();
        var row = await db.Users.AsNoTracking().SingleAsync(u => u.Id == user.Id);
        Assert.Equal(6, row.FailedLoginCount);
        Assert.Null(row.LockedUntil);
    }

    // ── List ceilings ─────────────────────────────────────────────────────────

    /// <summary>The open-invite list and the API-key list stop at their hard ceilings instead of returning every row.</summary>
    [Fact]
    public async Task Admin_lists_stop_at_their_hard_ceilings()
    {
        var user = await SeedUserAsync();
        Guid workspaceId;
        await using (var db = SeedDb())
            workspaceId = (await db.WorkspaceMemberships.AsNoTracking().FirstAsync(m => m.UserId == user.Id)).WorkspaceId;

        await using (var db = SeedDb())
        {
            var now = DateTimeOffset.UtcNow;
            db.WorkspaceInvites.AddRange(Enumerable.Range(0, ListLimits.OpenInvites + 5).Select(i => new WorkspaceInvite
            {
                Id = Guid.NewGuid(), WorkspaceId = workspaceId, Email = $"i{i}-{Uid()}@test.local", RoleId = UserRoleId,
                InvitedByUserId = user.Id, TokenHash = Sha256($"t{i}-{Uid()}"), ExpiresAt = now.AddDays(7),
                CreatedAt = now, CreatedBy = "system"
            }));
            db.ApiKeys.AddRange(Enumerable.Range(0, ListLimits.ApiKeys + 5).Select(i => new ApiKey
            {
                Id = Guid.NewGuid(), WorkspaceId = workspaceId, Name = $"k{i}", Prefix = $"wsk_{i:x8}",
                KeyHash = Sha256($"k{i}-{Uid()}"), Scopes = "activity.read", CreatedByUserId = user.Id,
                CreatedAt = now, CreatedBy = "system"
            }));
            await db.SaveChangesAsync();
        }

        await using var ctx = AsAnon();
        Assert.Equal(ListLimits.OpenInvites, (await ctx.Get<IWorkspaceInviteRepository>().ListOpenByWorkspaceAsync(workspaceId)).Count);
        Assert.Equal(ListLimits.ApiKeys, (await ctx.Get<IApiKeyRepository>().ListByWorkspaceAsync(workspaceId)).Count);
    }

    // ── Link rule ─────────────────────────────────────────────────────────────

    /// <summary>Notification links: http(s) or an app-relative path only.</summary>
    [Theory]
    [InlineData("https://example.com/a?b=1", true)]
    [InlineData("http://example.com", true)]
    [InlineData("/tickets/42", true)]
    [InlineData("", true)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("JaVaScRiPt:alert(1)", false)]
    [InlineData("data:text/html;base64,AAAA", false)]
    [InlineData("//evil.example.com", false)]
    [InlineData("/\\evil.example.com", false)]
    [InlineData("ftp://example.com", false)]
    [InlineData("example.com/path", false)]
    [InlineData("https://exa\tmple.com", false)]
    public void SafeLink_accepts_only_http_and_relative_links(string value, bool expected)
        => Assert.Equal(expected, SafeLink.IsSafe(value));

    /// <summary>Free-form social handles keep working, but a script or data scheme is refused.</summary>
    [Theory]
    [InlineData("fb.com/jsmith", true)]
    [InlineData("@jsmith", true)]
    [InlineData("https://twitter.com/jsmith", true)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("vbscript:msgbox(1)", false)]
    [InlineData("data:text/html,x", false)]
    public void SafeLink_social_rule_refuses_script_schemes(string value, bool expected)
        => Assert.Equal(expected, SafeLink.IsNotScriptable(value));
}
