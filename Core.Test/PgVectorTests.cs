using Core.Test.Infrastructure;
using Npgsql;
using Xunit;

namespace Core.Test;

/// <summary>
/// The test database image ships the pgvector extension, which the AI tables will need.
/// </summary>
[Collection("Integration")]
public sealed class PgVectorTests(PgContainerFixture pg)
{
    /// <summary>
    /// The <c>vector</c> extension can be enabled, also where the migrations already enabled it. The
    /// transaction is rolled back, so the shared test database is left unchanged.
    /// </summary>
    [Fact]
    public async Task Vector_extension_can_be_enabled()
    {
        await using var connection = new NpgsqlConnection(pg.ConnectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        await using var command = new NpgsqlCommand("CREATE EXTENSION IF NOT EXISTS vector", connection, transaction);
        await command.ExecuteNonQueryAsync();

        await transaction.RollbackAsync();
    }
}
