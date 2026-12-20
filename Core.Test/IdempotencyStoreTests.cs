using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Options;
using Core.Infrastructure.Persistence;
using Core.Infrastructure.Services;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>Integration tests (real PostgreSQL) for the durable <c>Idempotency-Key</c> store (S0.11, #149).</summary>
[Collection("Integration")]
public sealed class IdempotencyStoreTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private const string Route = "POST api/v1/check-ins";

    private static IOptions<IdempotencyOptions> Opts(int lockSeconds = 60) =>
        Options.Create(new IdempotencyOptions { TtlHours = 24, LockSeconds = lockSeconds });

    private async Task<IdempotencyClaim> BeginAsync(
        Guid user, Guid gym, Guid key, string hash = "h1", string route = Route, int lockSeconds = 60)
    {
        await using var db = SeedDb();
        return await new IdempotencyStore(db, Opts(lockSeconds)).TryBeginAsync(user, gym, route, key, hash);
    }

    private async Task CompleteAsync(Guid recordId, int status = 200, string body = "first")
    {
        await using var db = SeedDb();
        await new IdempotencyStore(db, Opts()).CompleteAsync(recordId, status, "application/json", System.Text.Encoding.UTF8.GetBytes(body));
    }

    /// <summary>The first request with a key starts.</summary>
    [Fact]
    public async Task First_request_starts()
    {
        var claim = await BeginAsync(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        Assert.Equal(IdempotencyOutcome.Started, claim.Outcome);
        Assert.NotEqual(Guid.Empty, claim.RecordId);
    }

    /// <summary>After the first request completes, the same key and request replays the stored answer.</summary>
    [Fact]
    public async Task Repeat_after_completion_replays_the_stored_answer()
    {
        var (user, gym, key) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var first = await BeginAsync(user, gym, key);
        await CompleteAsync(first.RecordId, 201, "stored-body");

        var repeat = await BeginAsync(user, gym, key);

        Assert.Equal(IdempotencyOutcome.Replay, repeat.Outcome);
        Assert.Equal(201, repeat.ResponseStatus);
        Assert.Equal("application/json", repeat.ResponseContentType);
        Assert.Equal("stored-body", System.Text.Encoding.UTF8.GetString(repeat.ResponseBody!));
    }

    /// <summary>The same key with a different request is a reuse, whether the first request is running or finished.</summary>
    [Fact]
    public async Task Same_key_with_a_different_request_is_a_reuse()
    {
        var (user, gym, key) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var first = await BeginAsync(user, gym, key, "h1");

        Assert.Equal(IdempotencyOutcome.KeyReused, (await BeginAsync(user, gym, key, "other")).Outcome);
        await CompleteAsync(first.RecordId);
        Assert.Equal(IdempotencyOutcome.KeyReused, (await BeginAsync(user, gym, key, "other")).Outcome);
    }

    /// <summary>A repeat while the first request still runs is "in progress" and does not start.</summary>
    [Fact]
    public async Task Repeat_while_the_first_runs_is_in_progress()
    {
        var (user, gym, key) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        await BeginAsync(user, gym, key);

        Assert.Equal(IdempotencyOutcome.InProgress, (await BeginAsync(user, gym, key)).Outcome);
    }

    /// <summary>The key belongs to one user, one gym and one route: any other combination starts its own request.</summary>
    [Fact]
    public async Task Key_is_scoped_to_user_gym_and_route()
    {
        var (user, gym, key) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        await BeginAsync(user, gym, key);

        Assert.Equal(IdempotencyOutcome.Started, (await BeginAsync(Guid.NewGuid(), gym, key)).Outcome);
        Assert.Equal(IdempotencyOutcome.Started, (await BeginAsync(user, Guid.NewGuid(), key)).Outcome);
        Assert.Equal(IdempotencyOutcome.Started, (await BeginAsync(user, gym, key, route: "POST api/v1/bookings")).Outcome);
    }

    /// <summary>Releasing a started request frees the key, so a retry starts again.</summary>
    [Fact]
    public async Task Release_frees_the_key()
    {
        var (user, gym, key) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var first = await BeginAsync(user, gym, key);
        await using (var db = SeedDb())
            await new IdempotencyStore(db, Opts()).ReleaseAsync(first.RecordId);

        Assert.Equal(IdempotencyOutcome.Started, (await BeginAsync(user, gym, key)).Outcome);
    }

    /// <summary>A completed answer is never removed by Release (only a running request can be released).</summary>
    [Fact]
    public async Task Release_does_not_delete_a_completed_answer()
    {
        var (user, gym, key) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var first = await BeginAsync(user, gym, key);
        await CompleteAsync(first.RecordId);
        await using (var db = SeedDb())
            await new IdempotencyStore(db, Opts()).ReleaseAsync(first.RecordId);

        Assert.Equal(IdempotencyOutcome.Replay, (await BeginAsync(user, gym, key)).Outcome);
    }

    /// <summary>A key past its expiry is forgotten: the same key starts a fresh request.</summary>
    [Fact]
    public async Task Expired_key_starts_again()
    {
        var (user, gym, key) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var first = await BeginAsync(user, gym, key);
        await CompleteAsync(first.RecordId);
        await using (var db = SeedDb())
            await db.IdempotencyRecords.Where(r => r.Id == first.RecordId)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.ExpiresAt, DateTimeOffset.UtcNow.AddMinutes(-1)));

        Assert.Equal(IdempotencyOutcome.Started, (await BeginAsync(user, gym, key)).Outcome);
    }

    /// <summary>A first request that died (lease ran out) does not block the key forever: a repeat takes it over.</summary>
    [Fact]
    public async Task Expired_lease_is_taken_over()
    {
        var (user, gym, key) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var first = await BeginAsync(user, gym, key);
        await using (var db = SeedDb())
            await db.IdempotencyRecords.Where(r => r.Id == first.RecordId)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.LockedUntil, DateTimeOffset.UtcNow.AddSeconds(-1)));

        var takeover = await BeginAsync(user, gym, key);

        Assert.Equal(IdempotencyOutcome.Started, takeover.Outcome);
        Assert.Equal(first.RecordId, takeover.RecordId);
        Assert.Equal(IdempotencyOutcome.InProgress, (await BeginAsync(user, gym, key)).Outcome);
    }

    /// <summary>Parallel requests with one key: exactly one starts, the others see it running.</summary>
    [Fact]
    public async Task Parallel_requests_start_exactly_once()
    {
        var (user, gym, key) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        var claims = await Task.WhenAll(Enumerable.Range(0, 12).Select(_ => BeginAsync(user, gym, key)));

        Assert.Equal(1, claims.Count(c => c.Outcome == IdempotencyOutcome.Started));
        Assert.Equal(11, claims.Count(c => c.Outcome == IdempotencyOutcome.InProgress));
    }

    /// <summary>The daily retention sweep deletes expired idempotency records and keeps live ones.</summary>
    [Fact]
    public async Task Retention_deletes_expired_records()
    {
        var (user, gym) = (Guid.NewGuid(), Guid.NewGuid());
        var old = await BeginAsync(user, gym, Guid.NewGuid());
        var live = await BeginAsync(user, gym, Guid.NewGuid());
        await using (var db = SeedDb())
            await db.IdempotencyRecords.Where(r => r.Id == old.RecordId)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.ExpiresAt, DateTimeOffset.UtcNow.AddHours(-2)));

        var services = new ServiceCollection();
        services.AddDbContext<CoreDbContext>(o => o.UseNpgsql(pg.ConnectionString));
        await using var provider = services.BuildServiceProvider();
        var sweeper = new DataRetentionService(
            provider.GetRequiredService<IServiceScopeFactory>(), Options.Create(new RetentionOptions()), NullLogger<DataRetentionService>.Instance);
        await sweeper.SweepAsync(CancellationToken.None);

        await using var check = SeedDb();
        Assert.False(await check.IdempotencyRecords.AnyAsync(r => r.Id == old.RecordId));
        Assert.True(await check.IdempotencyRecords.AnyAsync(r => r.Id == live.RecordId));
    }
}
