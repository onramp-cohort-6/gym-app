using System.Security.Cryptography;
using System.Text;
using Core.Application.Features.Account.Commands.RevokeOtherSessions;
using Core.Application.Features.Account.Commands.RevokeSession;
using Core.Application.Features.Account.Queries.GetMySessions;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Integration tests for self-service session/device management: listing active sessions,
/// revoking one, and revoking every session except the caller's own.
/// </summary>
[Collection("Integration")]
public sealed class AccountSessionsTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    [Fact]
    public async Task GetSessions_lists_active_sessions_and_flags_current()
    {
        var (user, currentSessionId, _) = await SeedUserWithSessionAsync();
        var (_, otherSessionId, _) = await SeedUserWithSessionAsync(user);

        await using var ctx = As(user.Id, user.Email, currentSessionId);
        var result = await ctx.Sender.Send(new GetMySessionsQuery());

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value!.Count);

        var current = result.Value.Single(s => s.SessionId == currentSessionId);
        var other = result.Value.Single(s => s.SessionId == otherSessionId);

        Assert.True(current.IsCurrentSession);
        Assert.False(other.IsCurrentSession);
    }

    [Fact]
    public async Task GetSessions_does_not_include_another_users_sessions()
    {
        var (userA, sessionA, _) = await SeedUserWithSessionAsync();
        await SeedUserWithSessionAsync(); // unrelated user + session

        await using var ctx = As(userA.Id, userA.Email, sessionA);
        var result = await ctx.Sender.Send(new GetMySessionsQuery());

        Assert.True(result.IsSuccess);
        Assert.Single(result.Value!);
        Assert.Equal(sessionA, result.Value![0].SessionId);
    }

    [Fact]
    public async Task RevokeSession_revokes_the_named_session_only()
    {
        var (user, sessionA, tokenA) = await SeedUserWithSessionAsync();
        var (_, sessionB, tokenB) = await SeedUserWithSessionAsync(user);

        await using var ctx1 = As(user.Id, user.Email, sessionA);
        var revoke = await ctx1.Sender.Send(new RevokeSessionCommand(sessionB));
        Assert.True(revoke.IsSuccess);

        await using var ctx2 = As(user.Id, user.Email, sessionA);
        var sessions = await ctx2.Sender.Send(new GetMySessionsQuery());

        Assert.True(sessions.IsSuccess);
        Assert.Single(sessions.Value!);
        Assert.Equal(sessionA, sessions.Value![0].SessionId);

        // Silence unused-variable warnings — tokenA/tokenB document what each session holds.
        Assert.NotEmpty(tokenA);
        Assert.NotEmpty(tokenB);
    }

    [Fact]
    public async Task RevokeSession_for_unknown_or_foreign_session_returns_not_found()
    {
        var (userA, sessionA, _) = await SeedUserWithSessionAsync();
        var (_, sessionB, _) = await SeedUserWithSessionAsync(); // belongs to a different user

        await using var ctx = As(userA.Id, userA.Email, sessionA);
        var result = await ctx.Sender.Send(new RevokeSessionCommand(sessionB));

        Assert.False(result.IsSuccess);
        Assert.Equal("Session.NotFound", result.Error.Code);
    }

    [Fact]
    public async Task RevokeOtherSessions_revokes_everything_except_the_caller_session()
    {
        var (user, currentSessionId, _) = await SeedUserWithSessionAsync();
        await SeedUserWithSessionAsync(user);
        await SeedUserWithSessionAsync(user);

        await using var ctx1 = As(user.Id, user.Email, currentSessionId);
        var revoke = await ctx1.Sender.Send(new RevokeOtherSessionsCommand());
        Assert.True(revoke.IsSuccess);

        await using var ctx2 = As(user.Id, user.Email, currentSessionId);
        var sessions = await ctx2.Sender.Send(new GetMySessionsQuery());

        Assert.True(sessions.IsSuccess);
        Assert.Single(sessions.Value!);
        Assert.Equal(currentSessionId, sessions.Value![0].SessionId);
    }

    [Fact]
    public async Task RevokeOtherSessions_without_a_known_current_session_is_refused()
    {
        var (user, _, _) = await SeedUserWithSessionAsync();

        // Caller with no "sid" claim resolvable (e.g. a pre-Step-2 access token)
        await using var ctx = As(user.Id, user.Email, sessionId: null);
        var result = await ctx.Sender.Send(new RevokeOtherSessionsCommand());

        Assert.False(result.IsSuccess);
        Assert.Equal("Session.Unknown", result.Error.Code);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    /// <summary>
    /// Seeds a user (unless one is supplied) plus one active refresh-token session for them.
    /// Returns the user, the session's SessionId, and the plain-text refresh token.
    /// </summary>
    private async Task<(User User, Guid SessionId, string PlainToken)> SeedUserWithSessionAsync(User? existingUser = null)
    {
        var newUserId = Guid.NewGuid();
        var user = existingUser ?? new User
        {
            Id = newUserId,
            Email = $"sess-{Uid()}@test.local",
            FirstName = "Session User",
            PasswordHash = "x",
            IsActive = true,
            EmailVerified = true,
            Mfa = new MfaSettings { UserId = newUserId },
            Notifications = new NotificationSettings { UserId = newUserId }
        };

        var sessionId = Guid.NewGuid();
        var plainToken = $"tok-{Uid()}";

        await using var db = SeedDb();
        if (existingUser is null)
            db.Users.Add(user);

        db.RefreshTokens.Add(new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            SessionId = sessionId,
            TokenHash = Sha256(plainToken),
            IpAddress = "127.0.0.1",
            UserAgent = "xunit-test-agent",
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(30),
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = "system"
        });
        await db.SaveChangesAsync();

        return (user, sessionId, plainToken);
    }

    private static string Sha256(string input)
    {
        var bytes = Encoding.UTF8.GetBytes(input);
        return Convert.ToHexString(SHA256.HashData(bytes));
    }
}
