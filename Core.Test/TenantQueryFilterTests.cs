using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using Core.Application.Common.Interfaces;
using Core.Domain.Common;
using Core.Infrastructure.Persistence;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>A probe row owned by one gym; the real gym tables do not exist yet.</summary>
public sealed class TenantProbeRow : IGymScoped
{
    public Guid Id { get; set; }
    public Guid WorkspaceId { get; set; }
    public string Name { get; set; } = "";
}

/// <summary>A tiny context that applies the same <see cref="TenantQueryFilter"/> as <c>CoreDbContext</c> to the probe row.</summary>
public sealed class TenantProbeContext(DbContextOptions<TenantProbeContext> options, ITenantScope scope)
    : DbContext(options), ITenantFilterSource
{
    public DbSet<TenantProbeRow> Rows => Set<TenantProbeRow>();
    public Guid? CurrentWorkspaceId => scope.WorkspaceId;
    public bool TenantFilterBypassed => scope.IsBypassed;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TenantProbeRow>().ToTable("TenantProbeRows");
        TenantQueryFilter.Apply(modelBuilder, this);
    }
}

/// <summary>
/// Behaviour of the global tenancy filter, shown on a probe entity: own gym only, nothing without a
/// workspace (fail closed), and an explicit bypass that is scoped and needs a reason.
/// </summary>
public sealed class TenantQueryFilterTests(PgContainerFixture pg) : IClassFixture<PgContainerFixture>
{
    private static readonly Guid GymA = Guid.NewGuid();
    private static readonly Guid GymB = Guid.NewGuid();

    private static TenantScope NewScope() => new(NullLogger<TenantScope>.Instance);

    private static TenantProbeContext NewContext(string connectionString, ITenantScope scope)
        => new(new DbContextOptionsBuilder<TenantProbeContext>().UseNpgsql(connectionString).Options, scope);

    private async Task<string> EnsureProbeDatabaseAsync()
    {
        var probe = new NpgsqlConnectionStringBuilder(pg.ConnectionString) { Database = "tenant_probe" }.ConnectionString;
        await using (var admin = new NpgsqlConnection(pg.ConnectionString))
        {
            await admin.OpenAsync();
            await using var exists = new NpgsqlCommand("SELECT 1 FROM pg_database WHERE datname = 'tenant_probe'", admin);
            if (await exists.ExecuteScalarAsync() is null)
            {
                await using var create = new NpgsqlCommand("CREATE DATABASE tenant_probe", admin);
                await create.ExecuteNonQueryAsync();
            }
        }

        await using var setup = NewContext(probe, NewScope());
        await setup.Database.EnsureCreatedAsync();
        return probe;
    }

    private static async Task SeedAsync(string connectionString, string nameA, string nameB)
    {
        var scope = NewScope();
        using var bypass = scope.Bypass("test seed");
        await using var ctx = NewContext(connectionString, scope);
        ctx.Rows.AddRange(
            new TenantProbeRow { Id = Guid.NewGuid(), WorkspaceId = GymA, Name = nameA },
            new TenantProbeRow { Id = Guid.NewGuid(), WorkspaceId = GymB, Name = nameB });
        await ctx.SaveChangesAsync();
    }

    /// <summary>A context scoped to one gym sees only that gym's rows, and a second context in the same process sees its own gym's rows (the filter is not frozen to the first context).</summary>
    [Fact]
    public async Task Rows_of_another_gym_are_invisible()
    {
        var cs = await EnsureProbeDatabaseAsync();
        var tag = Guid.NewGuid().ToString("N");
        await SeedAsync(cs, "a-" + tag, "b-" + tag);

        var scopeA = NewScope();
        scopeA.UseWorkspace(GymA);
        var scopeB = NewScope();
        scopeB.UseWorkspace(GymB);

        await using var ctxA = NewContext(cs, scopeA);
        await using var ctxB = NewContext(cs, scopeB);

        var namesA = await ctxA.Rows.Where(r => r.Name.EndsWith(tag)).Select(r => r.Name).ToListAsync();
        var namesB = await ctxB.Rows.Where(r => r.Name.EndsWith(tag)).Select(r => r.Name).ToListAsync();

        Assert.Equal(["a-" + tag], namesA);
        Assert.Equal(["b-" + tag], namesB);
    }

    /// <summary>With no workspace set (no caller, or a job that forgot to choose one) a gym-scoped query returns nothing, never everything.</summary>
    [Fact]
    public async Task No_workspace_means_no_rows()
    {
        var cs = await EnsureProbeDatabaseAsync();
        var tag = Guid.NewGuid().ToString("N");
        await SeedAsync(cs, "a-" + tag, "b-" + tag);

        await using var ctx = NewContext(cs, NewScope());

        Assert.Empty(await ctx.Rows.Where(r => r.Name.EndsWith(tag)).ToListAsync());
    }

    /// <summary>An explicit bypass shows every gym only while its scope is open, and it needs a reason.</summary>
    [Fact]
    public async Task Bypass_is_explicit_and_limited_to_its_scope()
    {
        var cs = await EnsureProbeDatabaseAsync();
        var tag = Guid.NewGuid().ToString("N");
        await SeedAsync(cs, "a-" + tag, "b-" + tag);

        var scope = NewScope();
        await using var ctx = NewContext(cs, scope);

        Assert.Throws<ArgumentException>(() => scope.Bypass(" "));

        using (scope.Bypass("test: cross-gym read"))
            Assert.Equal(2, await ctx.Rows.CountAsync(r => r.Name.EndsWith(tag)));

        Assert.False(scope.IsBypassed);
        Assert.Empty(await ctx.Rows.Where(r => r.Name.EndsWith(tag)).ToListAsync());
    }
}
