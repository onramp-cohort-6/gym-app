using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Core.Infrastructure.Persistence;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// S4a migration proof on production-shaped data: migrate to the migration BEFORE
/// <c>AddUsernameNormalizedUnique</c>, seed legacy rows with raw SQL, migrate forward.
/// Case-insensitive duplicates among non-deleted users abort the migration and leave no
/// column, index or history row behind; clean data backfills and existing rows stay unchanged.
/// </summary>
[Collection("Integration")]
public sealed class UsernameMigrationTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private const string PreMigration = "20261115171744_AddWorkspaceKindAndInstallationSettings";
    private const string ThisMigration = "20261115180704_AddUsernameNormalizedUnique";

    [Fact]
    public async Task Case_insensitive_duplicates_abort_the_migration_and_leave_nothing_behind()
    {
        await using var legacy = await LegacyDbAsync();
        var db = legacy.Db;
        await InsertUserAsync(db, "Maria.K");
        await InsertUserAsync(db, "maria.k");
        await InsertUserAsync(db, "MARIA.K", deleted: true);

        var ex = await Assert.ThrowsAnyAsync<Exception>(() => db.GetService<IMigrator>().MigrateAsync());

        Assert.Contains("collide case-insensitively", ex.ToString());
        Assert.Contains("maria.k (2 users)", ex.ToString());
        Assert.False(await ScalarAsync(db, "SELECT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name='Users' AND column_name='UsernameNormalized')"));
        Assert.False(await ScalarAsync(db, "SELECT EXISTS (SELECT 1 FROM pg_indexes WHERE indexname='IX_Users_UsernameNormalized')"));
        Assert.False(await ScalarAsync(db, $"SELECT EXISTS (SELECT 1 FROM \"__EFMigrationsHistory\" WHERE \"MigrationId\"='{ThisMigration}')"));
    }

    [Fact]
    public async Task Clean_legacy_data_is_backfilled_and_existing_users_are_unchanged()
    {
        await using var legacy = await LegacyDbAsync();
        var db = legacy.Db;
        var maria = await InsertUserAsync(db, "Maria.K");
        var badFormat = await InsertUserAsync(db, "  Bad Name!  ");
        var none = await InsertUserAsync(db, null);
        var deletedTwin = await InsertUserAsync(db, "maria.k", deleted: true);
        var before = new Dictionary<Guid, string?>();
        foreach (var id in new[] { maria, badFormat, none, deletedTwin }) before[id] = await RowJsonAsync(db, id);

        await db.GetService<IMigrator>().MigrateAsync();

        foreach (var (id, json) in before) Assert.Equal(json, await RowJsonAsync(db, id));
        Assert.Equal("maria.k", await TextAsync(db, $"SELECT \"UsernameNormalized\" FROM \"Users\" WHERE \"Id\"='{maria}'"));
        Assert.Equal("bad name!", await TextAsync(db, $"SELECT \"UsernameNormalized\" FROM \"Users\" WHERE \"Id\"='{badFormat}'"));
        Assert.Null(await TextAsync(db, $"SELECT \"UsernameNormalized\" FROM \"Users\" WHERE \"Id\"='{none}'"));
        Assert.True(await ScalarAsync(db, "SELECT EXISTS (SELECT 1 FROM pg_indexes WHERE indexname='IX_Users_UsernameNormalized' AND indexdef LIKE '%UNIQUE%' AND indexdef LIKE '%IsDeleted%')"));

        // Sign-in path: the legacy user is found by the backfilled key, password hash untouched.
        var found = await db.Users.AsNoTracking().SingleAsync(u => u.UsernameNormalized == "maria.k" && !u.IsDeleted);
        Assert.Equal(maria, found.Id);
        Assert.Equal("legacy-hash", found.PasswordHash);
    }

    // ── helpers ───────────────────────────────────────────────────────────

    private sealed class LegacyDb(CoreDbContext db, ServiceProvider provider, AsyncServiceScope scope, Func<Task> drop) : IAsyncDisposable
    {
        public CoreDbContext Db => db;
        public async ValueTask DisposeAsync()
        {
            await scope.DisposeAsync();
            await provider.DisposeAsync();
            await drop();
        }
    }

    private async Task<LegacyDb> LegacyDbAsync()
    {
        var dbName = $"s4alegacy_{Uid()}";
        await ExecOnServerAsync($"CREATE DATABASE \"{dbName}\"");
        var cs = new NpgsqlConnectionStringBuilder(pg.ConnectionString) { Database = dbName }.ConnectionString;
        var services = new ServiceCollection();
        services.AddDbContext<CoreDbContext>(o => o.UseNpgsql(cs));
        var provider = services.BuildServiceProvider();
        var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CoreDbContext>();
        await db.GetService<IMigrator>().MigrateAsync(PreMigration);
        return new LegacyDb(db, provider, scope, () => ExecOnServerAsync($"DROP DATABASE IF EXISTS \"{dbName}\" WITH (FORCE)"));
    }

    private static async Task<Guid> InsertUserAsync(CoreDbContext db, string? username, bool deleted = false)
    {
        var id = Guid.NewGuid();
        await db.Database.ExecuteSqlRawAsync(
            """
            INSERT INTO "Users" ("Id", "Email", "Username", "FirstName", "LastName", "PasswordHash", "IsActive", "IsDeleted",
                                 "IsPlatformAdmin", "MustChangeCredentials", "EmailVerified", "CreatedAt", "CreatedBy")
            VALUES ({0}, {1}, {2}, 'Legacy', 'User', 'legacy-hash', true, {3}, false, false, true, '2024-06-01T00:00:00Z', 'legacy-import');
            """,
            id, $"legacy-{Guid.NewGuid():N}@test.local", new NpgsqlParameter<string?>("u", username), deleted);
        return id;
    }

    private async Task ExecOnServerAsync(string sql)
    {
        await using var conn = new NpgsqlConnection(pg.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task<object?> RawAsync(CoreDbContext db, string sql)
    {
        var conn = db.Database.GetDbConnection();
        if (conn.State != System.Data.ConnectionState.Open) await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        var r = await cmd.ExecuteScalarAsync();
        return r is DBNull ? null : r;
    }

    private static async Task<bool> ScalarAsync(CoreDbContext db, string sql) => (bool)(await RawAsync(db, sql))!;
    private static async Task<string?> TextAsync(CoreDbContext db, string sql) => (string?)await RawAsync(db, sql);
    private static Task<string?> RowJsonAsync(CoreDbContext db, Guid id) =>
        TextAsync(db, $"SELECT (to_jsonb(u) - 'UsernameNormalized' - 'MustChangePassword' - 'PasswordChangedAt' - 'IsAssistant' - 'FailedLoginCount' - 'LockedUntil' - 'HasLocalPassword')::text FROM \"Users\" u WHERE u.\"Id\"='{id}'");
}
