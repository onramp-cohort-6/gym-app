using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Core.Application.Common.Features;
using Core.Domain.Features;
using Core.Infrastructure.Persistence;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// <c>TurnAccountingOffByDefault</c> and <c>TurnMembershipsOffByDefault</c> on their own database: the shared test database's
/// switch table is emptied by other tests, so the rows a migration writes can only be checked on a database that was just migrated.
/// </summary>
[Collection("Integration")]
public sealed class AccountingDefaultMigrationTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private const string PreMigration = "20261222194556_AddLevelsAndBadges";
    private const string PreMembershipsMigration = "20261229154603_AddBuddyMatching";

    /// <summary>
    /// A fresh database ends with accounting and memberships off for the platform and no other switch row for a gym feature.
    /// </summary>
    [Fact]
    public async Task A_fresh_database_has_only_accounting_and_memberships_off()
    {
        await WithDatabaseAsync(async db =>
        {
            await db.GetService<IMigrator>().MigrateAsync();

            var rows = await db.FeatureSwitches.AsNoTracking().Where(x => x.Key.StartsWith("gym.")).OrderBy(x => x.Key).ToListAsync();
            Assert.Equal(new[] { FeatureRegistry.Keys.GymAccounting, FeatureRegistry.Keys.GymMemberships }, rows.Select(x => x.Key));
            Assert.All(rows, row =>
            {
                Assert.Equal(FeatureLevel.Platform, row.Level);
                Assert.Equal(Guid.Empty, row.ScopeId);
                Assert.False(row.Enabled);
            });
        });
    }

    /// <summary>A platform row an admin already saved as on is turned off, without adding a second row.</summary>
    [Fact]
    public async Task A_saved_platform_row_is_turned_off()
    {
        await WithDatabaseAsync(async db =>
        {
            await db.GetService<IMigrator>().MigrateAsync(PreMigration);
            var saved = new FeatureSwitch
            {
                Id = Guid.NewGuid(), Key = FeatureRegistry.Keys.GymAccounting, Level = FeatureLevel.Platform,
                ScopeId = Guid.Empty, Enabled = true, UpdatedAt = DateTimeOffset.UtcNow,
            };
            db.FeatureSwitches.Add(saved);
            await db.SaveChangesAsync();

            await db.GetService<IMigrator>().MigrateAsync();

            var row = Assert.Single(await db.FeatureSwitches.AsNoTracking()
                .Where(x => x.Key == FeatureRegistry.Keys.GymAccounting).ToListAsync());
            Assert.Equal(saved.Id, row.Id);
            Assert.False(row.Enabled);
        });
    }

    /// <summary>A memberships platform row an admin already saved as on is turned off, without adding a second row.</summary>
    [Fact]
    public async Task A_saved_memberships_row_is_turned_off()
    {
        await WithDatabaseAsync(async db =>
        {
            await db.GetService<IMigrator>().MigrateAsync(PreMembershipsMigration);
            var saved = new FeatureSwitch
            {
                Id = Guid.NewGuid(), Key = FeatureRegistry.Keys.GymMemberships, Level = FeatureLevel.Platform,
                ScopeId = Guid.Empty, Enabled = true, UpdatedAt = DateTimeOffset.UtcNow,
            };
            db.FeatureSwitches.Add(saved);
            await db.SaveChangesAsync();

            await db.GetService<IMigrator>().MigrateAsync();

            var row = Assert.Single(await db.FeatureSwitches.AsNoTracking()
                .Where(x => x.Key == FeatureRegistry.Keys.GymMemberships).ToListAsync());
            Assert.Equal(saved.Id, row.Id);
            Assert.False(row.Enabled);
        });
    }

    private async Task WithDatabaseAsync(Func<CoreDbContext, Task> test)
    {
        var dbName = $"accounting_{Uid()}";
        await ExecOnServerAsync($"CREATE DATABASE \"{dbName}\"");
        try
        {
            var cs = new NpgsqlConnectionStringBuilder(pg.ConnectionString) { Database = dbName }.ConnectionString;
            var services = new ServiceCollection();
            services.AddDbContext<CoreDbContext>(o => o.UseNpgsql(cs));
            await using var provider = services.BuildServiceProvider();
            await using var scope = provider.CreateAsyncScope();
            await test(scope.ServiceProvider.GetRequiredService<CoreDbContext>());
        }
        finally
        {
            await ExecOnServerAsync($"DROP DATABASE IF EXISTS \"{dbName}\" WITH (FORCE)");
        }
    }

    private async Task ExecOnServerAsync(string sql)
    {
        await using var conn = new NpgsqlConnection(pg.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        await cmd.ExecuteNonQueryAsync();
    }
}
