using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OtpNet;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Features.Auth.Commands.Refresh;
using Core.Application.Features.Auth.Queries.Login;
using Core.Application.Features.Platform.Commands.RevokeAllSessions;
using Core.Domain.Identity;
using Core.Infrastructure.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Integration tests for <c>RevokeAllSessionsCommand</c> — the platform-admin emergency
/// command that revokes every refresh token, stores the access-token cutoff
/// (<c>AppSettings.TokensValidAfter</c>), broadcasts the revocation to realtime clients,
/// and returns a fresh token pair for the re-authenticated caller.
///
/// JWT validation itself lives in <c>Core.Api/Program.cs</c> and is not exercised here —
/// the cutoff seam (<see cref="IAccessTokenCutoff"/>) and the pure
/// <see cref="AccessTokenCutoffRule"/> are what the tests pin down instead.
/// </summary>
[Collection("Integration")]
public sealed class RevokeAllSessionsTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private const string KnownPassword = "Str0ng!Passw0rd#1";
    private static readonly PasswordHasher StaticPasswordHasher = new();

    // ── Authorization & re-authentication ─────────────────────────────────────

    [Fact]
    public async Task Non_platform_admin_is_forbidden()
    {
        var user = await SeedRegularUserAsync();

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new RevokeAllSessionsCommand(KnownPassword, null));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.Forbidden", result.Error.Code);
        Assert.Equal(ErrorType.Forbidden, result.Error.Type);
    }

    [Fact]
    public async Task Wrong_password_is_rejected()
    {
        var (admin, _) = await SeedPlatformAdminAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new RevokeAllSessionsCommand("Wr0ng!Passw0rd#9", null));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.InvalidCredentials", result.Error.Code);
        Assert.Equal(ErrorType.Unauthorized, result.Error.Type);
    }

    [Fact]
    public async Task Missing_password_fails_validation()
    {
        var (admin, _) = await SeedPlatformAdminAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new RevokeAllSessionsCommand("", null));

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public async Task Mfa_enabled_wrong_code_is_rejected()
    {
        var (admin, secret) = await SeedPlatformAdminAsync(enableTotp: true);
        var wrongCode = WrongTotpCode(secret!);

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new RevokeAllSessionsCommand(KnownPassword, wrongCode));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.InvalidCredentials", result.Error.Code);
    }

    [Fact]
    public async Task Mfa_enabled_missing_code_is_rejected()
    {
        var (admin, _) = await SeedPlatformAdminAsync(enableTotp: true);

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new RevokeAllSessionsCommand(KnownPassword, null));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.InvalidCredentials", result.Error.Code);
    }

    [Fact]
    public async Task Mfa_enabled_valid_totp_code_succeeds()
    {
        var (admin, secret) = await SeedPlatformAdminAsync(enableTotp: true);

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(
            new RevokeAllSessionsCommand(KnownPassword, GenerateTotpCode(secret!)));

        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error.Message}");
        Assert.NotEmpty(result.Value!.AccessToken);
        Assert.NotEmpty(result.Value.RefreshToken);
    }

    [Fact]
    public async Task Password_only_succeeds_when_mfa_is_not_enabled()
    {
        var (admin, _) = await SeedPlatformAdminAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new RevokeAllSessionsCommand(KnownPassword, null));

        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error.Message}");
        Assert.NotEmpty(result.Value!.AccessToken);
        Assert.NotEmpty(result.Value.RefreshToken);
    }

    // ── Revocation semantics ──────────────────────────────────────────────────

    /// <summary>
    /// The core invariant: after the command, every pre-existing refresh token in the
    /// database is revoked and exactly one unrevoked row remains — the caller's fresh
    /// session, issued after the cutoff was stored.
    /// </summary>
    [Fact]
    public async Task Revokes_every_refresh_token_and_issues_fresh_session_for_caller()
    {
        var sessionId = Guid.NewGuid();
        var (admin, _) = await SeedPlatformAdminAsync();
        await SeedRefreshTokensAsync(admin.Id, 1);
        var (userA, _) = await SeedUserWithTokensAsync(2);
        var (userB, _) = await SeedUserWithTokensAsync(1);

        await using var ctx = As(admin.Id, admin.Email, sessionId);
        var result = await ctx.Sender.Send(new RevokeAllSessionsCommand(KnownPassword, null));

        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error.Message}");

        await using var db = SeedDb();
        var unrevoked = await db.RefreshTokens.CountAsync(t => t.RevokedAt == null);
        Assert.Equal(1, unrevoked);

        var fresh = await db.RefreshTokens.SingleAsync(t => t.RevokedAt == null);
        Assert.Equal(admin.Id, fresh.UserId);
        Assert.Equal(sessionId, fresh.SessionId);
        Assert.NotEqual(userA.Id, admin.Id);
        Assert.NotEqual(userB.Id, admin.Id);
    }

    [Fact]
    public async Task Old_refresh_token_fails_after_revocation()
    {
        var (admin, _) = await SeedPlatformAdminAsync();
        var oldPlainTokens = await SeedRefreshTokensAsync(admin.Id, 1);

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new RevokeAllSessionsCommand(KnownPassword, null));
        Assert.True(result.IsSuccess);

        await using var anon = AsAnon();
        var refresh = await anon.Sender.Send(new RefreshCommand(oldPlainTokens[0]));

        Assert.False(refresh.IsSuccess);
        Assert.Equal("Auth.InvalidRefreshToken", refresh.Error.Code);
    }

    /// <summary>
    /// The caller keeps their session: the refresh token minted by the command itself
    /// must rotate normally.
    /// </summary>
    [Fact]
    public async Task Callers_new_refresh_token_still_works()
    {
        var (admin, _) = await SeedPlatformAdminAsync();

        string newRefreshToken;
        await using (var ctx = As(admin.Id, admin.Email))
        {
            var result = await ctx.Sender.Send(new RevokeAllSessionsCommand(KnownPassword, null));
            Assert.True(result.IsSuccess, $"Expected success but got: {result.Error.Message}");
            newRefreshToken = result.Value!.RefreshToken;
        }

        await using var anon = AsAnon();
        var refresh = await anon.Sender.Send(new RefreshCommand(newRefreshToken));

        Assert.True(refresh.IsSuccess, $"Expected fresh token to rotate but got: {refresh.Error.Message}");
        Assert.NotEmpty(refresh.Value!.AccessToken);
    }

    /// <summary>A brand-new sign-in after the cutoff must work — new tokens postdate it.</summary>
    [Fact]
    public async Task New_sign_in_works_after_revocation()
    {
        var (admin, _) = await SeedPlatformAdminAsync();
        var (user, _) = await SeedUserWithTokensAsync(0);

        await using (var ctx = As(admin.Id, admin.Email))
        {
            var result = await ctx.Sender.Send(new RevokeAllSessionsCommand(KnownPassword, null));
            Assert.True(result.IsSuccess);
        }

        await using var anon = AsAnon();
        var login = await anon.Sender.Send(new LoginQuery(user.Email, KnownPassword));

        Assert.True(login.IsSuccess, $"Expected login to succeed but got: {login.Error.Message}");
        Assert.NotEmpty(login.Value!.AccessToken);
    }

    // ── Access-token cutoff ────────────────────────────────────────────────────

    /// <summary>
    /// The stored cutoff rejects anything issued before it — including the same-second
    /// edge — while the caller's freshly minted access token survives.
    /// </summary>
    [Fact]
    public async Task Access_token_cutoff_rejects_tokens_issued_before_it()
    {
        var (admin, _) = await SeedPlatformAdminAsync();

        string accessToken;
        await using (var ctx = As(admin.Id, admin.Email))
        {
            var result = await ctx.Sender.Send(new RevokeAllSessionsCommand(KnownPassword, null));
            Assert.True(result.IsSuccess);
            accessToken = result.Value!.AccessToken;
        }

        await using var db = SeedDb();
        var cutoff = (await db.AppSettings.SingleAsync(s => s.Id == AppSettings.SingletonId)).TokensValidAfter;
        Assert.NotNull(cutoff);

        await using var probeCtx = As(admin.Id, admin.Email);
        var cutoffProbe = probeCtx.Get<IAccessTokenCutoff>();

        Assert.True(await cutoffProbe.IsRevokedAsync(cutoff.Value.AddSeconds(-1)));
        // Same-second edge: the cutoff's own second is NOT revoked.
        Assert.False(await cutoffProbe.IsRevokedAsync(cutoff.Value));
        Assert.False(await cutoffProbe.IsRevokedAsync(cutoff.Value.AddSeconds(1)));

        // The fresh access token's iat is at-or-after the cutoff second → survives.
        // (iat is a JWT payload property, not a Claim — read it via JwtSecurityToken.)
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(accessToken);
        var issuedAt = new DateTimeOffset(DateTime.SpecifyKind(jwt.IssuedAt, DateTimeKind.Utc));
        Assert.False(await cutoffProbe.IsRevokedAsync(issuedAt),
            $"fresh token iat={issuedAt:O} predates cutoff={cutoff.Value:O}");
    }

    /// <summary>
    /// The in-memory cutoff cache must reflect the new value in the same process that
    /// wrote it — priming the cache before the command and re-reading after proves the
    /// post-write refresh inside <see cref="IAccessTokenCutoff.SetValidAfterAsync"/>,
    /// not just a stale-null read.
    /// </summary>
    [Fact]
    public async Task Cutoff_cache_is_dropped_after_write()
    {
        var (admin, _) = await SeedPlatformAdminAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var probe = ctx.Get<IAccessTokenCutoff>();

        // Prime the cache with whatever cutoff is currently stored — the shared test DB
        // may already hold one from an earlier test, or none at all. Either way the
        // post-command read below must see the NEW value, which only happens if
        // SetValidAfterAsync actually refreshed this cached entry.
        _ = await probe.IsRevokedAsync(DateTimeOffset.UtcNow.AddDays(-1));

        var result = await ctx.Sender.Send(new RevokeAllSessionsCommand(KnownPassword, null));
        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error.Message}");

        await using var db = SeedDb();
        var cutoff = (await db.AppSettings.SingleAsync(s => s.Id == AppSettings.SingletonId)).TokensValidAfter;
        Assert.NotNull(cutoff);

        // Without the post-write cache refresh this would still serve the pre-command value.
        Assert.True(await probe.IsRevokedAsync(cutoff.Value.AddSeconds(-1)));
    }

    // ── Audit & realtime ───────────────────────────────────────────────────────

    [Fact]
    public async Task Activity_log_records_who_when_and_how_many()
    {
        var (admin, _) = await SeedPlatformAdminAsync();
        await SeedRefreshTokensAsync(admin.Id, 1);
        await SeedUserWithTokensAsync(2);

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new RevokeAllSessionsCommand(KnownPassword, null));
        Assert.True(result.IsSuccess);

        await using var db = SeedDb();
        var log = await db.ActivityLogs
            .Where(l => l.UserId == admin.Id && l.Action == "AllSessionsRevoked")
            .OrderByDescending(l => l.CreatedAt)
            .FirstOrDefaultAsync();

        Assert.NotNull(log);
        Assert.NotNull(log!.Metadata);

        using var doc = JsonDocument.Parse(log.Metadata!);
        var revokedCount = doc.RootElement.GetProperty("revokedRefreshTokens").GetInt32();
        Assert.True(revokedCount >= 3, $"Expected at least the 3 seeded tokens to be counted, got {revokedCount}");
    }

    [Fact]
    public async Task Realtime_signal_is_broadcast_to_close_connections()
    {
        var (admin, _) = await SeedPlatformAdminAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var spy = ctx.Get<CapturingSessionRevocationSignal>();

        var result = await ctx.Sender.Send(new RevokeAllSessionsCommand(KnownPassword, null));

        Assert.True(result.IsSuccess);
        Assert.True(spy.Called);
        Assert.NotNull(spy.RevokedAtUtc);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    /// <summary>
    /// A platform-admin user with a real password hash; returns the raw TOTP secret
    /// when <paramref name="enableTotp"/> is set. <c>As()</c> auto-provisions the
    /// Personal workspace + membership on first use.
    /// </summary>
    private async Task<(User User, string? TotpSecret)> SeedPlatformAdminAsync(bool enableTotp = false)
    {
        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            Email = $"revall-{Uid()}@test.local",
            FirstName = "Revoke",
            LastName = "Admin",
            PasswordHash = StaticPasswordHasher.HashPassword(KnownPassword),
            IsPlatformAdmin = true,
            IsActive = true,
            EmailVerified = true,
            Mfa = new MfaSettings { UserId = userId },
            Notifications = new NotificationSettings { UserId = userId },
        };

        string? secret = null;
        if (enableTotp)
        {
            secret = Base32Encoding.ToString(KeyGeneration.GenerateRandomKey(20));
            await using var protectorCtx = AsAnon();
            user.Mfa.IsTotpMfaEnabled = true;
            user.Mfa.TotpEnabledAt = DateTimeOffset.UtcNow;
            user.Mfa.TotpSecretEncrypted = protectorCtx.Get<ITotpSecretProtector>().Encrypt(secret);
        }

        await using var db = SeedDb();
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return (user, secret);
    }

    private async Task<User> SeedRegularUserAsync()
    {
        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            Email = $"revreg-{Uid()}@test.local",
            FirstName = "Regular",
            LastName = "User",
            PasswordHash = StaticPasswordHasher.HashPassword(KnownPassword),
            IsActive = true,
            EmailVerified = true,
            Mfa = new MfaSettings { UserId = userId },
            Notifications = new NotificationSettings { UserId = userId },
        };

        await using var db = SeedDb();
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    /// <summary>
    /// Seeds a user with a usable workspace membership plus <paramref name="tokenCount"/>
    /// active refresh-token rows. Returns the user and the plain-text tokens.
    /// </summary>
    private async Task<(User User, List<string> PlainTokens)> SeedUserWithTokensAsync(int tokenCount)
    {
        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            Email = $"revusr-{Uid()}@test.local",
            FirstName = "Token",
            LastName = "User",
            PasswordHash = StaticPasswordHasher.HashPassword(KnownPassword),
            IsActive = true,
            EmailVerified = true,
            Mfa = new MfaSettings { UserId = userId },
            Notifications = new NotificationSettings { UserId = userId },
        };
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"ws-{Uid()}" };
        user.LastWorkspaceId = workspace.Id;

        var (plainTokens, rows) = MakeRefreshTokenRows(user.Id, workspace.Id, tokenCount);

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            WorkspaceId = workspace.Id,
            RoleId = UserRoleId,
            IsActive = true,
            JoinedAt = DateTimeOffset.UtcNow,
        });
        db.RefreshTokens.AddRange(rows);
        await db.SaveChangesAsync();
        return (user, plainTokens);
    }

    /// <summary>Adds <paramref name="count"/> active refresh-token rows for an existing user.</summary>
    private async Task<List<string>> SeedRefreshTokensAsync(Guid userId, int count)
    {
        var (plainTokens, rows) = MakeRefreshTokenRows(userId, currentWorkspaceId: null, count);

        await using var db = SeedDb();
        db.RefreshTokens.AddRange(rows);
        await db.SaveChangesAsync();
        return plainTokens;
    }

    private static (List<string> PlainTokens, List<RefreshToken> Rows) MakeRefreshTokenRows(
        Guid userId, Guid? currentWorkspaceId, int count)
    {
        var plainTokens = new List<string>();
        var rows = new List<RefreshToken>();
        for (var i = 0; i < count; i++)
        {
            var plain = $"tok-{Uid()}";
            plainTokens.Add(plain);
            rows.Add(new RefreshToken
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                SessionId = Guid.NewGuid(),
                CurrentWorkspaceId = currentWorkspaceId,
                TokenHash = Sha256(plain),
                ExpiresAt = DateTimeOffset.UtcNow.AddDays(30),
                CreatedAt = DateTimeOffset.UtcNow,
                CreatedBy = "system",
            });
        }
        return (plainTokens, rows);
    }

    private static string GenerateTotpCode(string secretBase32) =>
        new Totp(Base32Encoding.ToBytes(secretBase32)).ComputeTotp();

    /// <summary>A 6-digit code that is definitely not the current TOTP for the secret.</summary>
    private static string WrongTotpCode(string secretBase32)
    {
        var valid = GenerateTotpCode(secretBase32);
        return valid == "000000" ? "111111" : "000000";
    }

    private static string Sha256(string input)
    {
        var bytes = Encoding.UTF8.GetBytes(input);
        return Convert.ToHexString(SHA256.HashData(bytes));
    }
}
