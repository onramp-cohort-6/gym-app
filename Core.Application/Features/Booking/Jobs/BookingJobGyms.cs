using Core.Application.Common.Features;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Jobs;

namespace Core.Application.Features.Booking.Jobs;

/// <summary>
/// The loop every booking job shares: one gym at a time, only usable gyms with booking switched on. A gym whose work throws
/// is logged and skipped, so it does not stop the gyms after it.
/// </summary>
public sealed class BookingJobGyms(
    ITenantScope tenantScope,
    IBookingJobRepository jobs,
    IWorkspaceRepository workspaces,
    IFeatureGate featureGate,
    IGymTimeZoneProvider timeZones,
    IJobExecutionContextAccessor executionContextAccessor)
{
    public IJobExecutionContext Log => executionContextAccessor.Current;

    public async Task ForEachAsync(IReadOnlyList<Guid> gymIds, string source, Func<Guid, TimeZoneInfo, Task> work, CancellationToken cancellationToken)
    {
        var done = 0;
        foreach (var gymId in gymIds)
        {
            try
            {
                tenantScope.UseWorkspace(gymId);
                var gym = await workspaces.GetByIdAsync(gymId, cancellationToken);
                var zone = await timeZones.GetAsync(gymId, cancellationToken);
                if (!zone.IsSuccess)
                    Log.Log(JobLogLevel.Warning, $"Gym {gymId} skipped: {zone.Error.Code}.", new { gymId }, source: source);
                else if (gym is { IsUsable: true, IsGym: true }
                         && await featureGate.IsWorkspaceEnabledAsync(FeatureRegistry.Keys.GymServices, gymId, cancellationToken))
                    await work(gymId, zone.Value!);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                jobs.DiscardChanges();
                Log.Log(JobLogLevel.Warning, $"Gym {gymId} failed and was skipped.", new { gymId }, ex, source);
            }

            Log.ReportProgress(++done, gymIds.Count, $"{done} of {gymIds.Count} gyms");
        }
    }
}
