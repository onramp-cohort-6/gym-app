using Microsoft.EntityFrameworkCore;

namespace Core.Infrastructure.Persistence;

internal sealed class JobLogDbContextFactory(string connectionString) : IDbContextFactory<CoreDbContext>
{
    public CoreDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<CoreDbContext>()
            .UseNpgsql(connectionString, npgsqlOptions =>
                npgsqlOptions.MigrationsAssembly(typeof(CoreDbContext).Assembly.FullName))
            .Options;

        return new CoreDbContext(options);
    }
}
