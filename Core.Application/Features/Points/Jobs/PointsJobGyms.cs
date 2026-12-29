using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Jobs;

namespace Core.Application.Features.Points.Jobs;

/// <summary>
/// The loop every points job shares: one usable gym at a time, with its time zone and the tenant scope set. A gym whose work
/// throws is logged and skipped, so it does not stop the gyms after it.
/// </summary>
public sealed class PointsJobGyms(
    ITenantScope tenantScope,
    IPointsJobRepository jobs,
    IJobExecutionContextAccessor executionContextAccessor)
{
    public IJobExecutionContext Log => executionContextAccessor.Current;

    public async Task ForEachAsync(string source, Func<Guid, TimeZoneInfo, Task> work, CancellationToken cancellationToken)
    {
        var gyms = await jobs.ListGymsAsync(cancellationToken);
        var done = 0;
        foreach (var gym in gyms)
        {
            try
            {
                var zone = GymTime.ResolveZone(gym.TimeZoneId);
                if (!zone.IsSuccess)
                    Log.Log(JobLogLevel.Warning, $"Gym {gym.Id} skipped: {zone.Error.Code}.", new { gymId = gym.Id }, source: source);
                else
                {
                    tenantScope.UseWorkspace(gym.Id);
                    await work(gym.Id, zone.Value!);
                }
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                Log.Log(JobLogLevel.Warning, $"Gym {gym.Id} failed and was skipped.", new { gymId = gym.Id }, ex, source);
            }

            Log.ReportProgress(++done, gyms.Count, $"{done} of {gyms.Count} gyms");
        }
    }
}
