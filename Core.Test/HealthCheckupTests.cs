using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Core.Application.Features.Auth.Commands.Register;
using Core.Application.Features.Auth.Queries.Login;
using Core.Domain.Identity;
using Core.Domain.Tickets;
using Core.Infrastructure.Persistence;
using Core.Infrastructure.Services;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>Account lockout, workspace-delete cleanup and the retention sweep (health check-up hardening).</summary>
[Collection("Integration")]
public sealed class HealthCheckupTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private async Task<string> RegisterAsync()
    {
        var email = $"{Uid()}@test.local";
        await using var ctx = AsAnon();
        var r = await ctx.Sender.Send(new RegisterCommand(email, "P@ssw0rd1234!", "User", null));
        Assert.True(r.IsSuccess);
        return email;
    }

    [Fact]
    public async Task Ten_wrong_passwords_lock_the_account_even_against_the_correct_password()
    {
        var email = await RegisterAsync();

        for (var i = 0; i < User.MaxFailedLogins; i++)
        {
            await using var ctx = AsAnon();
            var bad = await ctx.Sender.Send(new LoginQuery(email, "WrongPassword!99"));
            Assert.Equal("Auth.InvalidCredentials", bad.Error.Code);
        }

        await using var locked = AsAnon();
        var result = await locked.Sender.Send(new LoginQuery(email, "P@ssw0rd1234!"));

        // Same generic 401 as a wrong password: the lock is not an oracle.
        Assert.False(result.IsSuccess);
        Assert.Equal("Auth.InvalidCredentials", result.Error.Code);

        await using var db = SeedDb();
        var user = await db.Users.AsNoTracking().SingleAsync(u => u.Email == email);
        Assert.True(user.LockedUntil > DateTimeOffset.UtcNow);
    }

    [Fact]
    public async Task A_correct_password_resets_the_failure_counter()
    {
        var email = await RegisterAsync();

        for (var i = 0; i < User.MaxFailedLogins - 1; i++)
        {
            await using var ctx = AsAnon();
            await ctx.Sender.Send(new LoginQuery(email, "WrongPassword!99"));
        }

        await using (var ok = AsAnon())
            Assert.True((await ok.Sender.Send(new LoginQuery(email, "P@ssw0rd1234!"))).IsSuccess);

        await using var db = SeedDb();
        var user = await db.Users.AsNoTracking().SingleAsync(u => u.Email == email);
        Assert.Equal(0, user.FailedLoginCount);
        Assert.Null(user.LockedUntil);
    }

    [Fact]
    public async Task An_unlocked_account_can_log_in_again_once_the_lock_expires()
    {
        var email = await RegisterAsync();
        await using (var db = SeedDb())
        {
            var user = await db.Users.SingleAsync(u => u.Email == email);
            user.LockedUntil = DateTimeOffset.UtcNow.AddMinutes(-1);
            await db.SaveChangesAsync();
        }

        await using var ctx = AsAnon();
        Assert.True((await ctx.Sender.Send(new LoginQuery(email, "P@ssw0rd1234!"))).IsSuccess);
    }

    [Fact]
    public async Task Deleting_a_workspace_removes_its_tickets()
    {
        var email = await RegisterAsync();
        await using var db = SeedDb();
        var user = await db.Users.AsNoTracking().SingleAsync(u => u.Email == email);
        var workspaceId = await db.WorkspaceMemberships.Where(m => m.UserId == user.Id).Select(m => m.WorkspaceId).SingleAsync();
        var ticketId = Guid.NewGuid();
        db.Tickets.Add(new Ticket { Id = ticketId, WorkspaceId = workspaceId, CreatedByUserId = user.Id, Title = "t" });
        await db.SaveChangesAsync();

        await db.Database.ExecuteSqlRawAsync("UPDATE \"Users\" SET \"LastWorkspaceId\" = NULL WHERE \"Id\" = {0}", user.Id);
        await db.Database.ExecuteSqlRawAsync("DELETE FROM \"Workspaces\" WHERE \"Id\" = {0}", workspaceId);

        Assert.False(await db.Tickets.AnyAsync(t => t.Id == ticketId));
    }

    [Fact]
    public async Task The_retention_sweep_removes_expired_tokens_and_keeps_live_ones()
    {
        var email = await RegisterAsync();
        Guid userId;
        await using (var db = SeedDb())
            userId = (await db.Users.AsNoTracking().SingleAsync(u => u.Email == email)).Id;

        var now = DateTimeOffset.UtcNow;
        Guid expired = Guid.NewGuid(), live = Guid.NewGuid();
        await using (var db = SeedDb())
        {
            db.RefreshTokens.Add(new RefreshToken { Id = expired, UserId = userId, TokenHash = Uid(), ExpiresAt = now.AddDays(-10), SessionId = Guid.NewGuid() });
            db.RefreshTokens.Add(new RefreshToken { Id = live, UserId = userId, TokenHash = Uid(), ExpiresAt = now.AddDays(10), SessionId = Guid.NewGuid() });
            await db.SaveChangesAsync();
        }

        var services = new ServiceCollection();
        services.AddDbContext<CoreDbContext>(o => o.UseNpgsql(pg.ConnectionString));
        await using var provider = services.BuildServiceProvider();
        var sweeper = new DataRetentionService(provider.GetRequiredService<IServiceScopeFactory>(), Microsoft.Extensions.Options.Options.Create(new RetentionOptions()), NullLogger<DataRetentionService>.Instance);

        await sweeper.SweepAsync(CancellationToken.None);

        await using var check = SeedDb();
        Assert.False(await check.RefreshTokens.AnyAsync(t => t.Id == expired));
        Assert.True(await check.RefreshTokens.AnyAsync(t => t.Id == live));
    }

    [Fact]
    public async Task Email_is_case_insensitive_and_a_deleted_account_no_longer_blocks_it()
    {
        var local = Uid();
        await using (var first = AsAnon())
            Assert.True((await first.Sender.Send(new RegisterCommand($"{local}@Test.Local", "P@ssw0rd1234!", "A", null))).IsSuccess);

        await using (var dup = AsAnon())
        {
            var again = await dup.Sender.Send(new RegisterCommand($"{local}@test.local", "P@ssw0rd1234!", "B", null));
            Assert.False(again.IsSuccess); // same account, different case
        }

        await using (var db = SeedDb())
            await db.Database.ExecuteSqlRawAsync("UPDATE \"Users\" SET \"IsDeleted\" = true WHERE lower(\"Email\"::text) = {0}", $"{local}@test.local");

        await using var reuse = AsAnon();
        var reuseResult = await reuse.Sender.Send(new RegisterCommand($"{local}@test.local", "P@ssw0rd1234!", "C", null));
        Assert.True(reuseResult.IsSuccess, reuseResult.Error.Code + ": " + reuseResult.Error.Message);
    }

    [Fact]
    public async Task A_legacy_password_hash_is_upgraded_on_the_next_successful_login()
    {
        var email = await RegisterAsync();
        var salt = System.Security.Cryptography.RandomNumberGenerator.GetBytes(16);
        var key = System.Security.Cryptography.Rfc2898DeriveBytes.Pbkdf2(
            "P@ssw0rd1234!", salt, 100_000, System.Security.Cryptography.HashAlgorithmName.SHA256, 32);
        var legacy = new byte[49];
        legacy[0] = 0x01;
        salt.CopyTo(legacy, 1);
        key.CopyTo(legacy, 17);
        await using (var db = SeedDb())
            await db.Database.ExecuteSqlRawAsync("UPDATE \"Users\" SET \"PasswordHash\" = {0} WHERE \"Email\" = {1}", Convert.ToBase64String(legacy), email);

        await using (var ctx = AsAnon())
            Assert.True((await ctx.Sender.Send(new LoginQuery(email, "P@ssw0rd1234!"))).IsSuccess);

        await using var check = SeedDb();
        var hash = (await check.Users.AsNoTracking().SingleAsync(u => u.Email == email)).PasswordHash;
        Assert.Equal(0x02, Convert.FromBase64String(hash)[0]);

        await using var again = AsAnon();
        Assert.True((await again.Sender.Send(new LoginQuery(email, "P@ssw0rd1234!"))).IsSuccess);
    }

    [Fact]
    public async Task A_password_of_eleven_characters_is_refused_and_twelve_is_accepted()
    {
        await using var short_ = AsAnon();
        var refused = await short_.Sender.Send(new RegisterCommand($"{Uid()}@test.local", "Aa1!aaaaaaa", "User", null));
        Assert.False(refused.IsSuccess);
        Assert.Contains(refused.Error.FieldErrors!["Password"], m => m.Contains("at least 12"));

        await using var ok = AsAnon();
        Assert.True((await ok.Sender.Send(new RegisterCommand($"{Uid()}@test.local", "Aa1!aaaaaaaa", "User", null))).IsSuccess);
    }
}
