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
/// Phase 6 migration proof on production-shaped data: migrate to the migration BEFORE <c>AddPhoneLogin</c>, seed confirmed numbers
/// with raw SQL (including the duplicates nothing used to prevent), migrate forward, and check the resolution rules. The oldest
/// confirmation keeps a number (unless another account's SMS/WhatsApp two-factor depends on it), the others are unconfirmed and
/// logged, a deleted account gives its numbers up, a number that cannot be normalised keeps its confirmation without a value,
/// and unconfirmed rows are untouched. The unique index exists afterwards and refuses a duplicate.
/// </summary>
[Collection("Integration")]
public sealed class PhoneLoginMigrationTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private const string PreMigration = "20261206120000_AddMfaResetRequests";

    /// <summary>Duplicates across accounts are resolved before the unique index is built, and every cleared row is logged.</summary>
    [Fact]
    public async Task Existing_duplicates_are_resolved_keeping_the_oldest_confirmation_and_logged()
    {
        await using var legacy = await LegacyDbAsync();
        var db = legacy.Db;

        // 1. Same number typed three ways on three accounts: the oldest confirmation (A) keeps it.
        var a = await InsertUserAsync(db);
        var b = await InsertUserAsync(db);
        var c = await InsertUserAsync(db);
        var aPhone = await InsertPhoneAsync(db, a, "+961", "03 123 456", verifiedAt: "2025-01-01T00:00:00Z");
        var bPhone = await InsertPhoneAsync(db, b, null, "+961 3 123 456", verifiedAt: "2025-06-01T00:00:00Z");
        var cPhone = await InsertPhoneAsync(db, c, null, "00961 3123456", verifiedAt: "2025-09-01T00:00:00Z");

        // 2. A number nobody else holds keeps its value.
        var d = await InsertUserAsync(db);
        var dPhone = await InsertPhoneAsync(db, d, null, "+1 (555) 000-1111", verifiedAt: "2025-02-01T00:00:00Z");

        // 3. A deleted account gives its confirmed number up; the living account that holds the same number keeps it.
        var deleted = await InsertUserAsync(db, deleted: true);
        var living = await InsertUserAsync(db);
        var deletedPhone = await InsertPhoneAsync(db, deleted, null, "+15550002222", verifiedAt: "2024-01-01T00:00:00Z");
        var livingPhone = await InsertPhoneAsync(db, living, null, "+15550002222", verifiedAt: "2025-03-01T00:00:00Z");

        // 4. A number that cannot be normalised (no country) keeps its confirmation but holds no value.
        var e = await InsertUserAsync(db);
        var ePhone = await InsertPhoneAsync(db, e, null, "555 0100", verifiedAt: "2025-04-01T00:00:00Z");

        // 5. SMS two-factor protects its number: H (confirmed later) keeps it because its MFA delivers there.
        var g = await InsertUserAsync(db);
        var h = await InsertUserAsync(db, smsMfa: true);
        var gPhone = await InsertPhoneAsync(db, g, null, "+15550003333", verifiedAt: "2025-01-01T00:00:00Z");
        var hPhone = await InsertPhoneAsync(db, h, null, "+15550003333", verifiedAt: "2025-08-01T00:00:00Z");

        // 6. The same account holding the same number twice keeps the older row.
        var i = await InsertUserAsync(db);
        var iOld = await InsertPhoneAsync(db, i, null, "+15550004444", verifiedAt: "2025-01-01T00:00:00Z", createdAt: "2024-01-01T00:00:00Z");
        var iNew = await InsertPhoneAsync(db, i, null, "+1 555 000 4444", verifiedAt: "2025-05-01T00:00:00Z", createdAt: "2024-06-01T00:00:00Z");

        // 7. Unconfirmed rows are left alone, whatever they say.
        var j = await InsertUserAsync(db);
        var jPhone = await InsertPhoneAsync(db, j, null, "+961 3 123 456", verifiedAt: null);

        await db.GetService<IMigrator>().MigrateAsync();

        Assert.Equal("+9613123456", await ValueAsync(db, aPhone));
        Assert.True(await VerifiedAsync(db, aPhone));
        foreach (var loser in new[] { bPhone, cPhone })
        {
            Assert.False(await VerifiedAsync(db, loser));
            Assert.Null(await ValueAsync(db, loser));
        }

        Assert.Equal("+15550001111", await ValueAsync(db, dPhone));

        Assert.False(await VerifiedAsync(db, deletedPhone));
        Assert.Null(await ValueAsync(db, deletedPhone));
        Assert.True(await VerifiedAsync(db, livingPhone));
        Assert.Equal("+15550002222", await ValueAsync(db, livingPhone));

        Assert.True(await VerifiedAsync(db, ePhone));
        Assert.Null(await ValueAsync(db, ePhone));

        Assert.True(await VerifiedAsync(db, hPhone));
        Assert.Equal("+15550003333", await ValueAsync(db, hPhone));
        Assert.False(await VerifiedAsync(db, gPhone));

        Assert.True(await VerifiedAsync(db, iOld));
        Assert.Equal("+15550004444", await ValueAsync(db, iOld));
        Assert.False(await VerifiedAsync(db, iNew));

        Assert.False(await VerifiedAsync(db, jPhone));
        Assert.Null(await ValueAsync(db, jPhone));

        // Logged: one row per cleared number, reason and a masked tail, never the number; the MFA flag is recorded.
        Assert.Equal(1L, await CountLogAsync(db, b, bPhone, "duplicateConfirmedNumber"));
        Assert.Equal(1L, await CountLogAsync(db, c, cPhone, "duplicateConfirmedNumber"));
        Assert.Equal(1L, await CountLogAsync(db, g, gPhone, "duplicateConfirmedNumber"));
        Assert.Equal(1L, await CountLogAsync(db, i, iNew, "duplicateConfirmedNumber"));
        Assert.Equal(1L, await CountLogAsync(db, deleted, deletedPhone, "accountDeleted"));
        Assert.Equal(0L, await CountLogAsync(db, a, aPhone, "duplicateConfirmedNumber"));
        Assert.Equal(0L, await CountLogAsync(db, j, jPhone, "duplicateConfirmedNumber"));
        Assert.Equal("3456", await TextAsync(db, $"SELECT \"Metadata\"->>'last4' FROM activity_logs WHERE \"EntityId\"='{b}' AND \"Action\"='PhoneUnconfirmed'"));
        Assert.DoesNotContain("961", await TextAsync(db, $"SELECT \"Metadata\"::text FROM activity_logs WHERE \"EntityId\"='{b}' AND \"Action\"='PhoneUnconfirmed'") ?? "");
        Assert.Equal("false", await TextAsync(db, $"SELECT \"Metadata\"->>'mfaAffected' FROM activity_logs WHERE \"EntityId\"='{g}' AND \"Action\"='PhoneUnconfirmed'"));

        // The index is there, partial and unique, and refuses a second confirmed holder of a value.
        Assert.True(await ScalarAsync(db, "SELECT EXISTS (SELECT 1 FROM pg_indexes WHERE indexname='IX_PhoneNumbers_NormalizedNumber' AND indexdef LIKE '%UNIQUE%' AND indexdef LIKE '%IsVerified%')"));
        await Assert.ThrowsAnyAsync<Exception>(() => db.Database.ExecuteSqlRawAsync(
            "UPDATE \"PhoneNumbers\" SET \"IsVerified\"=TRUE, \"NormalizedNumber\"='+9613123456' WHERE \"Id\"={0}", bPhone));
    }

    /// <summary>Clean data (no duplicates) migrates untouched apart from the stored value, and the column and index exist.</summary>
    [Fact]
    public async Task Clean_data_only_gains_the_normalised_value()
    {
        await using var legacy = await LegacyDbAsync();
        var db = legacy.Db;
        var user = await InsertUserAsync(db);
        var confirmed = await InsertPhoneAsync(db, user, "+44", "07911 123456", verifiedAt: "2025-01-01T00:00:00Z");
        var unconfirmed = await InsertPhoneAsync(db, user, null, "+15559990000", verifiedAt: null);
        Assert.False(await ScalarAsync(db, "SELECT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name='PhoneNumbers' AND column_name='NormalizedNumber')"));

        await db.GetService<IMigrator>().MigrateAsync();

        Assert.Equal("+447911123456", await ValueAsync(db, confirmed));
        Assert.True(await VerifiedAsync(db, confirmed));
        Assert.Null(await ValueAsync(db, unconfirmed));
        Assert.False(await VerifiedAsync(db, unconfirmed));
        Assert.Equal(0L, await ScalarLongAsync(db, "SELECT count(*) FROM activity_logs WHERE \"Action\"='PhoneUnconfirmed'"));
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
        var dbName = $"phonelegacy_{Uid()}";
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

    private static async Task<Guid> InsertUserAsync(CoreDbContext db, bool deleted = false, bool smsMfa = false)
    {
        var id = Guid.NewGuid();
        await db.Database.ExecuteSqlRawAsync(
            """
            INSERT INTO "Users" ("Id", "Email", "FirstName", "LastName", "PasswordHash", "IsActive", "IsDeleted",
                                 "IsPlatformAdmin", "MustChangeCredentials", "EmailVerified", "CreatedAt", "CreatedBy")
            VALUES ({0}, {1}, 'Legacy', 'User', 'legacy-hash', true, {2}, false, false, true, '2024-06-01T00:00:00Z', 'legacy-import');
            """,
            id, $"legacy-{Guid.NewGuid():N}@test.local", deleted);
        await db.Database.ExecuteSqlRawAsync(
            """
            INSERT INTO "MfaSettings" ("UserId", "IsTotpMfaEnabled", "IsEmailMfaEnabled", "IsSmsMfaEnabled", "IsWhatsAppMfaEnabled", "IsPushMfaEnabled", "PreferredMfaChannel")
            VALUES ({0}, false, false, {1}, false, false, 0);
            """,
            id, smsMfa);
        return id;
    }

    private static async Task<Guid> InsertPhoneAsync(
        CoreDbContext db, Guid userId, string? dialCode, string number, string? verifiedAt, string createdAt = "2024-06-01T00:00:00Z")
    {
        var id = Guid.NewGuid();
        await db.Database.ExecuteSqlRawAsync(
            """
            INSERT INTO "PhoneNumbers" ("Id", "UserId", "DialCode", "Number", "IsVerified", "VerifiedAt", "CreatedAt", "CreatedBy")
            VALUES ({0}, {1}, {2}, {3}, {4}, {5}::timestamptz, {6}::timestamptz, 'legacy-import');
            """,
            id, userId, new NpgsqlParameter<string?>("d", dialCode), number, verifiedAt is not null,
            new NpgsqlParameter<string?>("v", verifiedAt), createdAt);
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
    private static async Task<long> ScalarLongAsync(CoreDbContext db, string sql) => (long)(await RawAsync(db, sql))!;
    private static async Task<string?> TextAsync(CoreDbContext db, string sql) => (string?)await RawAsync(db, sql);
    private static Task<string?> ValueAsync(CoreDbContext db, Guid phoneId) =>
        TextAsync(db, $"SELECT \"NormalizedNumber\" FROM \"PhoneNumbers\" WHERE \"Id\"='{phoneId}'");
    private static async Task<bool> VerifiedAsync(CoreDbContext db, Guid phoneId) =>
        await ScalarAsync(db, $"SELECT \"IsVerified\" FROM \"PhoneNumbers\" WHERE \"Id\"='{phoneId}'");
    private static Task<long> CountLogAsync(CoreDbContext db, Guid userId, Guid phoneId, string reason) =>
        ScalarLongAsync(db, $"SELECT count(*) FROM activity_logs WHERE \"EntityId\"='{userId}' AND \"Action\"='PhoneUnconfirmed' AND \"Metadata\"->>'phoneNumberId'='{phoneId}' AND \"Metadata\"->>'reason'='{reason}'");
}
