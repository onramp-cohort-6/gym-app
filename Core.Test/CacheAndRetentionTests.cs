using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Testcontainers.Redis;
using Core.Application.Common.Interfaces;
using Core.Domain.Audit;
using Core.Domain.Features;
using Core.Domain.Identity;
using Core.Domain.Notifications;
using Core.Infrastructure.Caching;
using Core.Infrastructure.Persistence;
using Core.Infrastructure.Persistence.Repositories;
using Core.Infrastructure.Services;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

public sealed class RedisFixture : IAsyncLifetime
{
    private readonly RedisContainer _redis = new RedisBuilder("redis:7-alpine").Build();

    public string ConnectionString { get; private set; } = string.Empty;

    public async Task InitializeAsync()
    {
        await _redis.StartAsync();
        ConnectionString = _redis.GetConnectionString();
    }

    public Task DisposeAsync() => _redis.DisposeAsync().AsTask();
}

/// <summary>
/// The Redis cache for permission names and feature switches: that it is used, that every write
/// invalidates it at once (immediate revocation), that instances sharing a Redis do not collide, and that
/// an unreachable Redis degrades to PostgreSQL. Also the activity-log / notification retention sweep.
/// </summary>
[Collection("Integration")]
public sealed class CacheAndRetentionTests(PgContainerFixture pg, RedisFixture redis)
    : IntegrationTestBase(pg), IClassFixture<RedisFixture>
{
    private RedisAuthCache NewCache(string prefix, string? connection = null) => new(
        Options.Create(new RedisCacheOptions { ConnectionString = connection ?? redis.ConnectionString, KeyPrefix = prefix, TtlSeconds = 60 }),
        NullLogger<RedisAuthCache>.Instance);

    // ── the cache itself ──────────────────────────────────────────────────────

    [Fact]
    public async Task Cache_round_trips_and_removes_values()
    {
        using var cache = NewCache(Uid());
        await cache.SetAsync("k", new List<string> { "a", "b" });
        Assert.Equal(["a", "b"], await cache.GetAsync<List<string>>("k"));

        await cache.RemoveAsync(["k"]);
        Assert.Null(await cache.GetAsync<List<string>>("k"));
    }

    [Fact]
    public async Task Two_instances_with_different_prefixes_do_not_see_each_others_keys()
    {
        using var a = NewCache($"a-{Uid()}");
        using var b = NewCache($"b-{Uid()}");
        await a.SetAsync("shared-name", "from-a");

        Assert.Null(await b.GetAsync<string>("shared-name"));
    }

    [Fact]
    public async Task An_unreachable_redis_is_a_miss_not_an_error()
    {
        using var cache = NewCache(Uid(), "127.0.0.1:1,abortConnect=false,connectTimeout=200");

        Assert.Null(await cache.GetAsync<string>("k"));
        await cache.SetAsync("k", "v");
        await cache.RemoveAsync(["k"]);
    }

    [Fact]
    public async Task The_api_uses_redis_when_a_connection_string_is_configured_and_no_cache_otherwise()
    {
        await using (var with = await ApiHost.StartAsync(pg.ConnectionString, ("Redis__ConnectionString", redis.ConnectionString), ("Redis__KeyPrefix", Uid())))
            Assert.IsType<RedisAuthCache>(with.Services.GetRequiredService<IAuthCache>());

        await using var without = await ApiHost.StartAsync(pg.ConnectionString);
        Assert.IsType<NoOpAuthCache>(without.Services.GetRequiredService<IAuthCache>());
    }

    // ── permissions ───────────────────────────────────────────────────────────

    [Fact]
    public async Task Role_permissions_are_cached_and_a_change_is_visible_immediately()
    {
        using var cache = NewCache(Uid());
        await using var db = SeedDb();
        var roleId = Guid.NewGuid();
        db.Roles.Add(new Role { Id = roleId, Name = $"cache-{Uid()}", Level = 5 });
        var perms = await db.Permissions.AsNoTracking().OrderBy(p => p.Name).Take(2).ToListAsync();
        db.RolePermissions.Add(new RolePermission { RoleId = roleId, PermissionId = perms[0].Id });
        await db.SaveChangesAsync();

        var users = new UserRepository(db, NullLogger<UserRepository>.Instance, cache);
        var roles = new RoleRepository(db, NullLogger<RoleRepository>.Instance, cache);

        Assert.Equal([perms[0].Name], await users.GetPermissionNamesByRoleIdAsync(roleId));

        // A write that bypasses the repository is NOT seen: the value really comes from Redis.
        await using (var raw = SeedDb())
            await raw.Database.ExecuteSqlRawAsync("DELETE FROM \"RolePermissions\" WHERE \"RoleId\" = {0}", roleId);
        Assert.Equal([perms[0].Name], await users.GetPermissionNamesByRoleIdAsync(roleId));

        // Changing the permissions through the repository revokes at once.
        roles.RemoveRolePermissions(roleId);
        roles.AddRolePermissions([new RolePermission { RoleId = roleId, PermissionId = perms[1].Id }]);
        await roles.SaveChangesAsync();

        Assert.Equal([perms[1].Name], await users.GetPermissionNamesByRoleIdAsync(roleId));
    }

    // ── feature switches ──────────────────────────────────────────────────────

    [Fact]
    public async Task Feature_switches_are_cached_and_set_invalidates_at_once()
    {
        await ResetFeatureSwitchesAsync();
        using var cache = NewCache(Uid());
        await using var db = SeedDb();
        var repo = new FeatureSwitchRepository(db, cache);

        Assert.Null(await repo.GetPlatformSwitchAsync("tickets"));

        await repo.SetAsync("tickets", FeatureLevel.Platform, Guid.Empty, false);
        Assert.False(await repo.GetPlatformSwitchAsync("tickets"));

        // Bypassing the repository does not change what is served...
        await using (var raw = SeedDb())
            await raw.Database.ExecuteSqlRawAsync("UPDATE \"FeatureSwitches\" SET \"Enabled\" = true");
        Assert.False(await repo.GetPlatformSwitchAsync("tickets"));

        // ...but a set through it is visible on the very next read.
        await repo.SetAsync("tickets", FeatureLevel.Platform, Guid.Empty, true);
        Assert.True(await repo.GetPlatformSwitchAsync("tickets"));

        await ResetFeatureSwitchesAsync();
    }

    [Fact]
    public async Task Removing_a_workspaces_switches_clears_its_cached_rows()
    {
        await ResetFeatureSwitchesAsync();
        using var cache = NewCache(Uid());
        await using var db = SeedDb();
        var repo = new FeatureSwitchRepository(db, cache);
        var workspaceId = Guid.NewGuid();
        var membershipId = Guid.NewGuid();

        await repo.SetAsync("tickets", FeatureLevel.Organisation, workspaceId, false);
        Assert.Single(await repo.GetApplicableAsync(["tickets"], workspaceId, membershipId));

        await repo.RemoveForWorkspaceAsync(workspaceId, [membershipId]);

        Assert.Empty(await repo.GetApplicableAsync(["tickets"], workspaceId, membershipId));
        await ResetFeatureSwitchesAsync();
    }

    // ── retention ─────────────────────────────────────────────────────────────

    private DataRetentionService Sweeper(RetentionOptions options, out ServiceProvider provider)
    {
        var services = new ServiceCollection();
        services.AddDbContext<CoreDbContext>(o => o.UseNpgsql(pg.ConnectionString));
        provider = services.BuildServiceProvider();
        return new DataRetentionService(
            provider.GetRequiredService<IServiceScopeFactory>(), Options.Create(options), NullLogger<DataRetentionService>.Instance);
    }

    [Fact]
    public async Task Retention_deletes_old_activity_logs_in_batches_and_keeps_recent_ones()
    {
        var marker = Uid();
        var recent = Guid.NewGuid();
        await using (var db = SeedDb())
        {
            for (var i = 0; i < 250; i++)
                db.ActivityLogs.Add(new ActivityLog { Id = Guid.NewGuid(), EntityType = marker, EntityId = Guid.Empty, Action = "Old", CreatedAt = DateTimeOffset.UtcNow.AddDays(-400) });
            db.ActivityLogs.Add(new ActivityLog { Id = recent, EntityType = marker, EntityId = Guid.Empty, Action = "Recent", CreatedAt = DateTimeOffset.UtcNow.AddDays(-5) });
            await db.SaveChangesAsync();
        }

        var sweeper = Sweeper(new RetentionOptions { ActivityLogDays = 365, NotificationDays = 0, BatchSize = 100 }, out var provider);
        await using (provider) await sweeper.SweepAsync(CancellationToken.None);

        await using var check = SeedDb();
        Assert.Equal(1, await check.ActivityLogs.CountAsync(a => a.EntityType == marker));
        Assert.True(await check.ActivityLogs.AnyAsync(a => a.Id == recent));
    }

    [Fact]
    public async Task Retention_of_zero_days_keeps_everything()
    {
        var marker = Uid();
        await using (var db = SeedDb())
        {
            db.ActivityLogs.Add(new ActivityLog { Id = Guid.NewGuid(), EntityType = marker, EntityId = Guid.Empty, Action = "Old", CreatedAt = DateTimeOffset.UtcNow.AddDays(-4000) });
            await db.SaveChangesAsync();
        }

        var sweeper = Sweeper(new RetentionOptions { ActivityLogDays = 0, NotificationDays = 0 }, out var provider);
        await using (provider) await sweeper.SweepAsync(CancellationToken.None);

        await using var check = SeedDb();
        Assert.Equal(1, await check.ActivityLogs.CountAsync(a => a.EntityType == marker));
    }

    [Fact]
    public async Task Retention_deletes_old_notifications_with_their_per_user_rows()
    {
        var user = Guid.NewGuid();
        Guid oldId = Guid.NewGuid(), newId = Guid.NewGuid();
        await using (var db = SeedDb())
        {
            db.Users.Add(new User
            {
                Id = user, Email = $"{Uid()}@test.local", PasswordHash = "x", IsActive = true, EmailVerified = true,
                Mfa = new MfaSettings { UserId = user }, Notifications = new NotificationSettings { UserId = user }
            });
            foreach (var (id, age) in new[] { (oldId, 400), (newId, 3) })
            {
                db.Notifications.Add(new Notification { Id = id, Title = "t", Body = "b", CreatedByUserId = user, CreatedAt = DateTimeOffset.UtcNow.AddDays(-age), CreatedBy = "t" });
                db.UserNotifications.Add(new UserNotification { Id = Guid.NewGuid(), NotificationId = id, UserId = user, DeliveredAt = DateTimeOffset.UtcNow });
            }
            await db.SaveChangesAsync();
        }

        var sweeper = Sweeper(new RetentionOptions { ActivityLogDays = 0, NotificationDays = 180 }, out var provider);
        await using (provider) await sweeper.SweepAsync(CancellationToken.None);

        await using var check = SeedDb();
        Assert.False(await check.Notifications.AnyAsync(n => n.Id == oldId));
        Assert.False(await check.UserNotifications.AnyAsync(n => n.NotificationId == oldId));
        Assert.True(await check.Notifications.AnyAsync(n => n.Id == newId));
        Assert.True(await check.UserNotifications.AnyAsync(n => n.NotificationId == newId));
    }
}
