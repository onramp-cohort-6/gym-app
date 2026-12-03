using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Hangfire;
using Microsoft.Extensions.Logging;

namespace Core.Infrastructure.BackgroundJobs;

public sealed class JobScheduleSynchronizer(
    IRecurringJobManager recurringJobManager,
    IJobRepository repository,
    ILogger<JobScheduleSynchronizer> logger) : IJobScheduleSynchronizer
{
    public async Task SyncAsync(CancellationToken cancellationToken = default)
    {
        foreach (var retiredKey in HangfireJobScheduler.RetiredKeys)
            recurringJobManager.RemoveIfExists(retiredKey);

        var definitions = await repository.GetDefinitionsForSchedulingAsync(cancellationToken);
        foreach (var definition in definitions)
        {
            if (!HangfireJobScheduler.IsKnownKey(definition.Key))
                continue;

            if (!definition.IsEnabled)
            {
                recurringJobManager.RemoveIfExists(definition.Key);
                continue;
            }

            var zone = JobCronService.ResolveTimeZone(definition.TimeZoneId);
            recurringJobManager.AddOrUpdate(
                definition.Key,
                HangfireJobScheduler.ResolveRecurringInvocation(definition.Key),
                definition.CronExpression,
                new RecurringJobOptions { TimeZone = zone });
        }

        logger.LogInformation("Job schedules synchronized from database definitions. Definitions={Count}", definitions.Count);
    }
}
