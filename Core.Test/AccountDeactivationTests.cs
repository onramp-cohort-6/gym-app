using Core.Application.Features.Account.Commands.DeactivateAccount;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Integration tests for self-service account deactivation.
/// </summary>
[Collection("Integration")]
public sealed class AccountDeactivationTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    [Fact]
    public async Task Deactivate_sets_inactive_and_revokes_all_sessions()
    {
        var user = await SeedVerifiedUserAsync();
        await SeedActiveSessionAsync(user.Id);

        await using var ctx = As(user.Id, user.Email);
        var result = await ctx.Sender.Send(new DeactivateAccountCommand());
        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error.Message}");

        await using var db = SeedDb();
        var stored = db.Users.Single(u => u.Id == user.Id);
        Assert.False(stored.IsActive);

        var session = db.RefreshTokens.Single(t => t.UserId == user.Id);
        Assert.NotNull(session.RevokedAt);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private async Task<User> SeedVerifiedUserAsync()
    {
        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            Email = $"deact-{Uid()}@test.local",
            FirstName = "Deactivation User",
            PasswordHash = "x",
            IsActive = true,
            EmailVerified = true,
            Mfa = new MfaSettings { UserId = userId },
            Notifications = new NotificationSettings { UserId = userId }
        };

        await using var db = SeedDb();
        db.Users.Add(user);
        await db.SaveChangesAsync();

        return user;
    }

    private async Task SeedActiveSessionAsync(Guid userId)
    {
        await using var db = SeedDb();
        db.RefreshTokens.Add(new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            SessionId = Guid.NewGuid(),
            TokenHash = $"hash-{Uid()}",
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(30),
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = "system"
        });
        await db.SaveChangesAsync();
    }
}
