using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Core.Infrastructure.Persistence;
using Testcontainers.PostgreSql;
using Xunit;

namespace Core.Test.Infrastructure;

/// <summary>
/// Spins up a real PostgreSQL 17 container once per test collection and runs all EF
/// migrations against it.  Shared across every test class in the "Integration" collection
/// so the container starts only once — keeping the suite fast.
/// </summary>
public sealed class PgContainerFixture : IAsyncLifetime
{
    // PostgreSqlBuilder in Testcontainers.PostgreSql 4.x takes the image tag directly
    // in its constructor — the parameterless overload is obsolete.
    private readonly PostgreSqlContainer _pg = new PostgreSqlBuilder("pgvector/pgvector:0.8.7-pg17-trixie")
        .Build();

    public string ConnectionString { get; private set; } = string.Empty;

    public async Task InitializeAsync()
    {
        await _pg.StartAsync();
        ConnectionString = _pg.GetConnectionString();
        await MigrateAsync();
    }

    public Task DisposeAsync() => _pg.DisposeAsync().AsTask();

    private async Task MigrateAsync()
    {
        var services = new ServiceCollection();
        services.AddDbContext<CoreDbContext>(o => o.UseNpgsql(ConnectionString));
        await using var sp = services.BuildServiceProvider();
        await using var scope = sp.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<CoreDbContext>().Database.MigrateAsync();
    }
}
