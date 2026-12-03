using System.Security.Cryptography;
using System.Text;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Features.Account.Queries.GetMySessions;
using Core.Application.Features.Auth.Commands.Refresh;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Core.Test;

/// <summary>
/// Phase 18: the session-rotation anomaly signal. Covers the pure <see cref="SessionAnomalyRule"/>
/// and the integration of the rule into refresh-token rotation (activity log + security alert,
/// never a refusal) and into <c>GET /account/sessions</c> (flag + reasons, own sessions only).
/// </summary>
[Collection("Integration")]
public sealed class SessionAnomalyTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private const string Chrome = "Mozilla/5.0 (Windows NT 10.0) Chrome/120.0.0.0";
    private const string ChromeNewer = "Mozilla/5.0 (Windows NT 10.0) Chrome/121.0.0.0";
    private const string Curl = "curl/8.5.0";

    private static SessionRotationSample Sample(string? ip, string? ua, DateTimeOffset at)
        => new(Guid.Empty, ip, ua, at);

    /// <summary>A chain with one client string, one address and a few rotations raises nothing.</summary>
    [Fact]
    public void Rule_normal_chain_has_no_reasons()
    {
        var now = DateTimeOffset.UtcNow;
        var chain = Enumerable.Range(0, 6)
            .Select(i => Sample("10.0.0.1", Chrome, now.AddMinutes(-15 * i)))
            .ToList();

        Assert.Empty(SessionAnomalyRule.Evaluate(chain, now));
    }

    /// <summary>A browser version bump is the same client family and must not look like a different client.</summary>
    [Fact]
    public void Rule_version_bump_is_not_a_user_agent_change()
    {
        var now = DateTimeOffset.UtcNow;
        var chain = new[] { Sample("10.0.0.1", Chrome, now.AddHours(-1)), Sample("10.0.0.1", ChromeNewer, now) };

        Assert.Empty(SessionAnomalyRule.Evaluate(chain, now));
    }

    /// <summary>A different client family inside the window is reported.</summary>
    [Fact]
    public void Rule_different_client_family_is_reported()
    {
        var now = DateTimeOffset.UtcNow;
        var chain = new[] { Sample("10.0.0.1", Chrome, now.AddHours(-1)), Sample("10.0.0.1", Curl, now) };

        Assert.Equal([SessionAnomalyRule.UserAgentChanged], SessionAnomalyRule.Evaluate(chain, now));
    }

    /// <summary>One address change is ordinary (mobile, Wi-Fi); three distinct addresses in the window is hopping.</summary>
    [Fact]
    public void Rule_network_hopping_needs_three_addresses()
    {
        var now = DateTimeOffset.UtcNow;
        var two = new[] { Sample("10.0.0.1", Chrome, now.AddHours(-2)), Sample("10.0.0.2", Chrome, now) };
        var three = two.Append(Sample("10.0.0.3", Chrome, now.AddMinutes(1))).ToList();

        Assert.Empty(SessionAnomalyRule.Evaluate(two, now));
        Assert.Equal([SessionAnomalyRule.NetworkHopping], SessionAnomalyRule.Evaluate(three, now.AddMinutes(1)));
    }

    /// <summary>The burst reason holds at the threshold inside the burst window, and not when the rotations are spread out.</summary>
    [Fact]
    public void Rule_rotation_burst_counts_inside_the_burst_window_only()
    {
        var now = DateTimeOffset.UtcNow;
        var burst = Enumerable.Range(0, SessionAnomalyRule.BurstThreshold)
            .Select(i => Sample("10.0.0.1", Chrome, now.AddSeconds(-i))).ToList();
        var spread = Enumerable.Range(0, SessionAnomalyRule.BurstThreshold)
            .Select(i => Sample("10.0.0.1", Chrome, now.AddMinutes(-10 * i))).ToList();

        Assert.Equal([SessionAnomalyRule.RotationBurst], SessionAnomalyRule.Evaluate(burst, now));
        Assert.Empty(SessionAnomalyRule.Evaluate(spread, now));
    }

    /// <summary>Observations older than the window are ignored.</summary>
    [Fact]
    public void Rule_ignores_samples_outside_the_window()
    {
        var now = DateTimeOffset.UtcNow;
        var chain = new[] { Sample("10.0.0.1", Chrome, now.AddDays(-3)), Sample("10.0.0.1", Curl, now) };

        Assert.Empty(SessionAnomalyRule.Evaluate(chain, now));
    }

    /// <summary>NewReasons reports a reason only when the candidate rotation causes it, not on every later one.</summary>
    [Fact]
    public void Rule_new_reasons_are_reported_once()
    {
        var now = DateTimeOffset.UtcNow;
        var existing = new[] { Sample("10.0.0.1", Chrome, now.AddMinutes(-15)) };

        var first = SessionAnomalyRule.NewReasons(existing, Sample("10.0.0.1", Curl, now), now);
        Assert.Equal([SessionAnomalyRule.UserAgentChanged], first);

        var chainAfter = existing.Append(Sample("10.0.0.1", Curl, now)).ToList();
        var second = SessionAnomalyRule.NewReasons(chainAfter, Sample("10.0.0.1", Curl, now.AddMinutes(15)), now.AddMinutes(15));
        Assert.Empty(second);
    }

    /// <summary>
    /// Rotating from a different client succeeds (detection never blocks), writes a
    /// <c>SessionAnomalyDetected</c> activity row for that session and notifies the user.
    /// </summary>
    [Fact]
    public async Task Refresh_from_a_different_client_succeeds_logs_and_alerts()
    {
        var (user, sessionId, token) = await SeedSessionAsync(ip: "10.0.0.1", userAgent: Chrome);

        await using var ctx = AsAnon();
        var current = (TestCurrentUserService)ctx.Get<ICurrentUserService>();
        current.IpAddress = "10.0.0.1";
        current.UserAgent = Curl;
        var result = await ctx.Sender.Send(new RefreshCommand(token));

        Assert.True(result.IsSuccess, result.IsSuccess ? "" : result.Error.Message);

        await using var db = SeedDb();
        var log = await db.ActivityLogs.SingleAsync(a => a.UserId == user.Id && a.Action == "SessionAnomalyDetected");
        Assert.Equal(sessionId, log.EntityId);
        Assert.Contains(SessionAnomalyRule.UserAgentChanged, log.Metadata!);
        Assert.True(await db.UserNotifications.AnyAsync(n => n.UserId == user.Id));
    }

    /// <summary>A normal rotation from the same client and address leaves no anomaly trace.</summary>
    [Fact]
    public async Task Refresh_from_the_same_client_raises_nothing()
    {
        var (user, _, token) = await SeedSessionAsync(ip: "10.0.0.1", userAgent: Chrome);

        await using var ctx = AsAnon();
        var current = (TestCurrentUserService)ctx.Get<ICurrentUserService>();
        current.IpAddress = "10.0.0.1";
        current.UserAgent = ChromeNewer;
        var result = await ctx.Sender.Send(new RefreshCommand(token));

        Assert.True(result.IsSuccess);
        await using var db = SeedDb();
        Assert.False(await db.ActivityLogs.AnyAsync(a => a.UserId == user.Id && a.Action == "SessionAnomalyDetected"));
        Assert.False(await db.UserNotifications.AnyAsync(n => n.UserId == user.Id));
    }

    /// <summary>The session list marks a session whose chain changed client, with the reason, and leaves a clean session unflagged.</summary>
    [Fact]
    public async Task Session_list_flags_only_the_anomalous_session()
    {
        var (user, flaggedSession, _) = await SeedSessionAsync(ip: "10.0.0.1", userAgent: Chrome);
        // An earlier, already-rotated row of the same session from another client family.
        await AddChainRowAsync(user.Id, flaggedSession, "10.0.0.1", Curl, DateTimeOffset.UtcNow.AddMinutes(-30), revoked: true);
        var (_, cleanSession, _) = await SeedSessionAsync(ip: "10.0.0.9", userAgent: Chrome, existingUser: user);

        await using var ctx = As(user.Id, user.Email!, cleanSession);
        var result = await ctx.Sender.Send(new GetMySessionsQuery());

        Assert.True(result.IsSuccess);
        var flagged = result.Value!.Single(s => s.SessionId == flaggedSession);
        var clean = result.Value.Single(s => s.SessionId == cleanSession);
        Assert.True(flagged.IsSuspicious);
        Assert.Equal([SessionAnomalyRule.UserAgentChanged], flagged.AnomalyReasons);
        Assert.False(clean.IsSuspicious);
        Assert.Empty(clean.AnomalyReasons);
    }

    /// <summary>Another user's anomalous session never shows up in, or taints, the caller's list.</summary>
    [Fact]
    public async Task Session_list_never_exposes_another_users_signal()
    {
        var (other, otherSession, _) = await SeedSessionAsync(ip: "10.0.0.1", userAgent: Chrome);
        await AddChainRowAsync(other.Id, otherSession, "10.0.0.1", Curl, DateTimeOffset.UtcNow.AddMinutes(-30), revoked: true);
        var (me, mySession, _) = await SeedSessionAsync(ip: "10.0.0.2", userAgent: Chrome);

        await using var ctx = As(me.Id, me.Email!, mySession);
        var result = await ctx.Sender.Send(new GetMySessionsQuery());

        Assert.True(result.IsSuccess);
        var only = Assert.Single(result.Value!);
        Assert.Equal(mySession, only.SessionId);
        Assert.False(only.IsSuspicious);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private async Task<(User User, Guid SessionId, string PlainToken)> SeedSessionAsync(
        string ip, string userAgent, User? existingUser = null)
    {
        var userId = Guid.NewGuid();
        var user = existingUser ?? new User
        {
            Id = userId,
            Email = $"anom-{Uid()}@test.local",
            FirstName = "Anomaly User",
            PasswordHash = "x",
            IsActive = true,
            EmailVerified = true,
            Mfa = new MfaSettings { UserId = userId },
            Notifications = new NotificationSettings { UserId = userId }
        };
        var sessionId = Guid.NewGuid();
        var plain = $"tok-{Uid()}";

        await using var db = SeedDb();
        Guid workspaceId;
        if (existingUser is null)
        {
            var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"ws-{Uid()}" };
            workspaceId = workspace.Id;
            db.Workspaces.Add(workspace);
            db.Users.Add(user);
            db.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = user.Id, WorkspaceId = workspace.Id,
                RoleId = UserRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            });
        }
        else
        {
            workspaceId = await db.WorkspaceMemberships.Where(m => m.UserId == user.Id).Select(m => m.WorkspaceId).FirstAsync();
        }

        db.RefreshTokens.Add(new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            SessionId = sessionId,
            CurrentWorkspaceId = workspaceId,
            TokenHash = Sha256(plain),
            IpAddress = ip,
            UserAgent = userAgent,
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(30),
            CreatedAt = DateTimeOffset.UtcNow.AddMinutes(-5),
            CreatedBy = "system"
        });
        await db.SaveChangesAsync();
        return (user, sessionId, plain);
    }

    private async Task AddChainRowAsync(Guid userId, Guid sessionId, string ip, string userAgent, DateTimeOffset createdAt, bool revoked)
    {
        await using var db = SeedDb();
        db.RefreshTokens.Add(new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            SessionId = sessionId,
            TokenHash = Sha256($"old-{Uid()}"),
            IpAddress = ip,
            UserAgent = userAgent,
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(30),
            RevokedAt = revoked ? createdAt.AddMinutes(1) : null,
            CreatedAt = createdAt,
            CreatedBy = "system"
        });
        await db.SaveChangesAsync();
    }

    /// <summary>Replicates the SHA-256 hashing used by <c>TokenHasher</c>.</summary>
    private static string Sha256(string input)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(input)));
}
