using System.Security.Cryptography;
using System.Text;
using Core.Application.Features.Auth.Commands.Logout;
using Core.Application.Features.Auth.Commands.Refresh;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Core.Test;

/// <summary>
/// Integration tests for refresh token lifecycle: issuance, rotation, expiry, and revocation.
///
/// Refresh tokens are stored as SHA-256 hashes — the tests replicate that hashing logic
/// in <see cref="Sha256"/> when seeding tokens directly via <see cref="IntegrationTestBase.SeedDb"/>.
/// </summary>
[Collection("Integration")]
public sealed class RefreshTokenTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    /// <summary>
    /// A valid, non-expired, non-revoked refresh token must produce a successful response
    /// containing both a new access token and a new refresh token.
    /// Rotation is implicit: the returned refresh token must differ from the one consumed.
    /// </summary>
    [Fact]
    public async Task Refresh_with_valid_token_returns_new_token()
    {
        var (_, plainToken) = await SeedUserWithTokenAsync();

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new RefreshCommand(plainToken));

        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error.Message}");
        Assert.NotEmpty(result.Value!.RefreshToken);
        // Rotation: the returned token must differ from the one that was consumed
        Assert.NotEqual(plainToken, result.Value.RefreshToken);
    }

    /// <summary>
    /// After a successful refresh, the handler generates a signed JWT access token.
    /// A structurally valid JWT always contains exactly three dot-separated base64url segments
    /// (header, payload, signature). This test confirms the token structure without requiring
    /// the full JWT validation stack.
    /// </summary>
    [Fact]
    public async Task Refresh_returns_a_new_access_token()
    {
        var (_, plainToken) = await SeedUserWithTokenAsync();

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new RefreshCommand(plainToken));

        Assert.True(result.IsSuccess);
        // A valid JWT always has exactly 3 base64url parts separated by '.'
        var parts = result.Value!.AccessToken.Split('.');
        Assert.Equal(3, parts.Length);
    }

    /// <summary>
    /// Token rotation means the original token is revoked the moment it is used.
    /// After the first successful refresh, sending the same old token again must fail
    /// with <c>Auth.InvalidRefreshToken</c> — proving the revocation was persisted.
    /// This is a key security property: replay attacks with a stolen token are blocked.
    /// </summary>
    [Fact]
    public async Task Refresh_old_token_rejected_after_rotation()
    {
        var (_, plainToken) = await SeedUserWithTokenAsync();

        // First refresh — succeeds and rotates the token
        await using var ctx1 = AsAnon();
        var first = await ctx1.Sender.Send(new RefreshCommand(plainToken));
        Assert.True(first.IsSuccess);

        // Using the OLD token again must fail — it was revoked during rotation
        await using var ctx2 = AsAnon();
        var second = await ctx2.Sender.Send(new RefreshCommand(plainToken));

        Assert.False(second.IsSuccess);
        Assert.Equal("Auth.InvalidRefreshToken", second.Error.Code);
    }

    /// <summary>
    /// The freshly-issued token returned from a rotation must itself be valid.
    /// This confirms that the handler stores the new token hash before returning,
    /// allowing the client to use it in the next refresh cycle.
    /// </summary>
    [Fact]
    public async Task Refresh_new_token_from_rotation_is_valid()
    {
        var (_, plainToken) = await SeedUserWithTokenAsync();

        // First refresh — consume original token
        await using var ctx1 = AsAnon();
        var first = await ctx1.Sender.Send(new RefreshCommand(plainToken));
        Assert.True(first.IsSuccess);
        var rotatedToken = first.Value!.RefreshToken;

        // Second refresh with the newly-issued token — must also succeed
        await using var ctx2 = AsAnon();
        var second = await ctx2.Sender.Send(new RefreshCommand(rotatedToken));

        Assert.True(second.IsSuccess, $"Expected rotated token to be valid but got: {second.Error.Message}");
        Assert.NotEmpty(second.Value!.RefreshToken);
    }

    /// <summary>
    /// Rotation replaces the refresh-token row but must carry the same SessionId forward,
    /// so "this device's session" stays identifiable across the token's entire lifetime —
    /// otherwise session listing/revocation (AccountSessionsTests) couldn't track it.
    /// </summary>
    [Fact]
    public async Task Refresh_rotation_preserves_SessionId()
    {
        var (user, plainToken) = await SeedUserWithTokenAsync();

        Guid originalSessionId;
        await using (var db = SeedDb())
        {
            originalSessionId = db.RefreshTokens.Single(t => t.UserId == user.Id).SessionId;
        }
        Assert.NotEqual(Guid.Empty, originalSessionId);

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new RefreshCommand(plainToken));
        Assert.True(result.IsSuccess);

        await using var verifyDb = SeedDb();
        var rotatedRow = verifyDb.RefreshTokens.Single(t => t.UserId == user.Id && t.RevokedAt == null);
        Assert.Equal(originalSessionId, rotatedRow.SessionId);
    }

    /// <summary>
    /// When a user explicitly logs out, the handler must mark the refresh token as revoked
    /// in the database. Any subsequent attempt to use that token for a refresh must be
    /// rejected with <c>Auth.InvalidRefreshToken</c>, confirming that logout terminates the session.
    /// </summary>
    [Fact]
    public async Task Logout_revokes_token_and_subsequent_refresh_fails()
    {
        var (_, plainToken) = await SeedUserWithTokenAsync();

        // Logout — should revoke the refresh token
        await using var ctx1 = AsAnon();
        var logout = await ctx1.Sender.Send(new LogoutCommand(plainToken));
        Assert.True(logout.IsSuccess, $"Expected logout to succeed but got: {logout.Error.Message}");

        // Attempting to refresh after logout must fail
        await using var ctx2 = AsAnon();
        var refresh = await ctx2.Sender.Send(new RefreshCommand(plainToken));

        Assert.False(refresh.IsSuccess);
        Assert.Equal("Auth.InvalidRefreshToken", refresh.Error.Code);
    }

    /// <summary>
    /// Calling <c>LogoutCommand</c> with a null token value is a degenerate input.
    /// The handler must return <c>Auth.InvalidRefreshToken</c> immediately without
    /// throwing a null-reference exception or hitting the database.
    /// </summary>
    [Fact]
    public async Task Logout_with_null_token_returns_error()
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new LogoutCommand(null!));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.InvalidRefreshToken", result.Error.Code);
    }

    /// <summary>
    /// A token that was never issued (not found in the <c>RefreshTokens</c> table) must
    /// be rejected during logout. The error code must be <c>Auth.InvalidRefreshToken</c>
    /// rather than a different code that might reveal whether a token "exists but is expired"
    /// vs "was never issued" — preventing information leakage.
    /// </summary>
    [Fact]
    public async Task Logout_with_unknown_token_returns_error()
    {
        await using var ctx = AsAnon();
        // A token that was never issued
        var result = await ctx.Sender.Send(new LogoutCommand($"ghost-{Uid()}"));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.InvalidRefreshToken", result.Error.Code);
    }

    /// <summary>
    /// Calling logout on an already-revoked token must still return <c>Result.Success()</c>.
    /// Logout is defined as idempotent: if the token is already invalid, the session is
    /// already terminated — there is nothing harmful about returning success. Clients
    /// should not be forced to track whether they have already logged out.
    /// </summary>
    [Fact]
    public async Task Logout_already_revoked_token_still_returns_success()
    {
        var (_, plainToken) = await SeedUserWithTokenAsync();

        // First logout — revokes the token
        await using var ctx1 = AsAnon();
        var first = await ctx1.Sender.Send(new LogoutCommand(plainToken));
        Assert.True(first.IsSuccess);

        // Second logout with same token — idempotent, must still succeed
        await using var ctx2 = AsAnon();
        var second = await ctx2.Sender.Send(new LogoutCommand(plainToken));

        Assert.True(second.IsSuccess);
    }

    /// <summary>
    /// A token whose <c>ExpiresAt</c> timestamp is in the past must be rejected during refresh.
    /// The handler checks <c>IsExpired</c> (i.e., <c>ExpiresAt &lt; UtcNow</c>) and returns
    /// <c>Auth.InvalidRefreshToken</c>. The same error code is returned for expired tokens
    /// as for revoked or unknown tokens, intentionally preventing token-state enumeration.
    /// </summary>
    [Fact]
    public async Task Refresh_expired_token_is_rejected()
    {
        // Seed a token whose ExpiresAt is in the past
        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            Email = $"exp-{Uid()}@test.local",
            FirstName = "Expired User",
            PasswordHash = "x",
            IsActive = true,
            Mfa = new MfaSettings { UserId = userId },
            Notifications = new NotificationSettings { UserId = userId }
        };
        var plainToken = $"tok-{Uid()}";
        var expiredToken = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = Sha256(plainToken),
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(-1),   // already expired
            CreatedAt = DateTimeOffset.UtcNow.AddDays(-31),
            CreatedBy = "system"
        };

        await using var db = SeedDb();
        db.Users.Add(user);
        db.RefreshTokens.Add(expiredToken);
        await db.SaveChangesAsync();

        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new RefreshCommand(plainToken));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.InvalidRefreshToken", result.Error.Code);
    }

    /// <summary>
    /// A null token string fails <c>RefreshCommandValidator</c>'s <c>NotEmpty()</c> rule,
    /// so the pipeline short-circuits before the handler executes. The result must
    /// be a failure — either a validation error or <c>Auth.InvalidRefreshToken</c>.
    /// </summary>
    [Fact]
    public async Task Refresh_with_null_token_returns_validation_error()
    {
        await using var ctx = AsAnon();
        var result = await ctx.Sender.Send(new RefreshCommand(null));

        Assert.False(result.IsSuccess);
    }

    /// <summary>
    /// A refresh token string that was never stored in the database
    /// (no matching SHA-256 hash in <c>RefreshTokens</c>) must be rejected
    /// with <c>Auth.InvalidRefreshToken</c>. Returning this same code for
    /// "not found", "expired", and "revoked" avoids leaking token lifecycle state to callers.
    /// </summary>
    [Fact]
    public async Task Refresh_with_unknown_token_returns_error()
    {
        await using var ctx = AsAnon();
        // A token that was never issued
        var result = await ctx.Sender.Send(new RefreshCommand($"ghost-{Uid()}"));

        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.InvalidRefreshToken", result.Error.Code);
    }

    /// <summary>
    /// Reusing a token that was already revoked by rotation is treated as evidence of a
    /// session breach (e.g. a stolen-then-rotated token). The handler must not just reject
    /// the replay — it must cascade-revoke every other active session belonging to that user,
    /// so a second, otherwise-untouched device session is also killed.
    /// </summary>
    [Fact]
    public async Task Refresh_reusing_revoked_token_cascades_to_revoke_all_other_sessions()
    {
        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            Email = $"cascade-{Uid()}@test.local",
            FirstName = "Cascade User",
            PasswordHash = "x",
            IsActive = true,
            Mfa = new MfaSettings { UserId = userId },
            Notifications = new NotificationSettings { UserId = userId }
        };
        // A usable membership is required for any refresh to succeed (batch A2).
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"ws-{Uid()}" };
        var tokenA = $"tok-a-{Uid()}";
        var tokenB = $"tok-b-{Uid()}";
        var refreshTokenA = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = Sha256(tokenA),
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(30),
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = "system"
        };
        var refreshTokenB = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = Sha256(tokenB),
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(30),
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = "system"
        };

        await using (var seedDb = SeedDb())
        {
            seedDb.Workspaces.Add(workspace);
            seedDb.Users.Add(user);
            seedDb.WorkspaceMemberships.Add(new WorkspaceMembership
            {
                Id = Guid.NewGuid(), UserId = user.Id, WorkspaceId = workspace.Id,
                RoleId = UserRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
            });
            seedDb.RefreshTokens.AddRange(refreshTokenA, refreshTokenB);
            await seedDb.SaveChangesAsync();
        }

        // Rotate token A — it becomes revoked, a new token A' is issued
        await using var ctx1 = AsAnon();
        var rotate = await ctx1.Sender.Send(new RefreshCommand(tokenA));
        Assert.True(rotate.IsSuccess);

        // Replay long after the rotation (outside the short grace window) — assumed breach
        await BackdateRevocationAsync(tokenA);
        await using var ctx2 = AsAnon();
        var replay = await ctx2.Sender.Send(new RefreshCommand(tokenA));
        Assert.False(replay.IsSuccess);
        Assert.Equal("Auth.InvalidRefreshToken", replay.Error.Code);

        // Token B, from an entirely separate session, must now be revoked too
        await using var ctx3 = AsAnon();
        var refreshB = await ctx3.Sender.Send(new RefreshCommand(tokenB));
        Assert.False(refreshB.IsSuccess);
        Assert.Equal("Auth.InvalidRefreshToken", refreshB.Error.Code);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    /// <summary>Moves a revoked token's <c>RevokedAt</c> into the past so a replay falls outside the rotation grace window.</summary>
    private async Task BackdateRevocationAsync(string plainToken)
    {
        var hash = Sha256(plainToken);
        await using var db = SeedDb();
        await db.RefreshTokens.Where(t => t.TokenHash == hash)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, DateTimeOffset.UtcNow.AddMinutes(-5)));
    }

    /// <summary>
    /// Seeds a user and a valid (non-expired, non-revoked) refresh token.
    /// Returns the user entity and the plain-text token string.
    /// </summary>
    private async Task<(User User, string PlainToken)> SeedUserWithTokenAsync()
    {
        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            Email = $"rtok-{Uid()}@test.local",
            FirstName = "Token User",
            PasswordHash = "x",
            IsActive = true,
            Mfa = new MfaSettings { UserId = userId },
            Notifications = new NotificationSettings { UserId = userId }
        };
        var plainToken = $"tok-{Uid()}";
        // Refresh needs a usable workspace membership to re-scope the session to (batch A2).
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"ws-{Uid()}" };
        var refreshToken = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            CurrentWorkspaceId = workspace.Id,
            TokenHash = Sha256(plainToken),
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(30),
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = "system"
        };

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = user.Id, WorkspaceId = workspace.Id,
            RoleId = UserRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        db.RefreshTokens.Add(refreshToken);
        await db.SaveChangesAsync();

        return (user, plainToken);
    }

    /// <summary>Replicates the SHA-256 hashing used by <c>TokenHasher</c>.</summary>
    private static string Sha256(string input)
    {
        var bytes = Encoding.UTF8.GetBytes(input);
        return Convert.ToHexString(SHA256.HashData(bytes));
    }
}
