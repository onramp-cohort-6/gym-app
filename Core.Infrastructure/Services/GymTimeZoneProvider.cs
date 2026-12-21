using Microsoft.EntityFrameworkCore;
using Core.Application.Common;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces;
using Core.Infrastructure.Persistence;

namespace Core.Infrastructure.Services;

/// <summary>
/// Reads <c>Workspace.TimeZone</c> for a gym and turns it into a <see cref="TimeZoneInfo"/>. <c>Workspaces</c> is the
/// tenant root (not <c>IGymScoped</c>), so the lookup works for any gym id, which jobs need. Scoped: each gym is read
/// once per scope, the answer (including a refusal) is then reused.
/// </summary>
public sealed class GymTimeZoneProvider(CoreDbContext db) : IGymTimeZoneProvider
{
    private readonly Dictionary<Guid, Result<TimeZoneInfo>> _known = [];

    public async Task<Result<TimeZoneInfo>> GetAsync(Guid workspaceId, CancellationToken cancellationToken = default)
    {
        if (_known.TryGetValue(workspaceId, out var cached))
        {
            return cached;
        }

        var row = await db.Workspaces
            .AsNoTracking()
            .Where(w => w.Id == workspaceId)
            .Select(w => new { w.TimeZone })
            .FirstOrDefaultAsync(cancellationToken);

        var result = row is null
            ? Result<TimeZoneInfo>.Failure(Error.NotFound("Gym.NotFound", "Gym not found."))
            : GymTime.ResolveZone(row.TimeZone);

        _known[workspaceId] = result;
        return result;
    }
}
