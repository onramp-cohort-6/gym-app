using Core.Api.Services;
using Core.Application.Common.Interfaces;
using Hangfire;
using Hangfire.PostgreSql;

namespace Core.Api.Jobs;

/// <summary>
/// Hosting of the background jobs engine: Hangfire storage (PostgreSQL, its own <c>hangfire</c> schema in CoreDb),
/// the Hangfire server, the SignalR run-event publisher, and the startup sync that turns the
/// <c>JobDefinitions</c> rows into Hangfire recurring jobs. Everything else (repositories, executor, cron
/// service, scheduler) is registered by <c>AddInfrastructure</c>.
/// </summary>
public static class JobsHosting
{
    public static IServiceCollection AddJobsEngine(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHangfire(hangfire => hangfire.UsePostgreSqlStorage(
            options => options.UseNpgsqlConnection(configuration.GetConnectionString("CoreDb")),
            new PostgreSqlStorageOptions { SchemaName = "hangfire", PrepareSchemaIfNecessary = true }));
        services.AddHangfireServer();

        // Must come after AddInfrastructure: its no-op publisher is the default, the last registration wins.
        services.AddScoped<IJobRunEventPublisher, SignalRJobRunEventPublisher>();
        return services;
    }

    /// <summary>Creates or updates one Hangfire recurring job per enabled definition and removes disabled ones.</summary>
    public static async Task SyncJobSchedulesAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<IJobScheduleSynchronizer>().SyncAsync();
    }
}
