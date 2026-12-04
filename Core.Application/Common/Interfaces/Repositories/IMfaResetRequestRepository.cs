using Core.Domain.Identity;

namespace Core.Application.Common.Interfaces.Repositories;

/// <summary>
/// Storage of the delayed self-service MFA reset requests. Every state change is one conditional UPDATE, so the owner's cancel,
/// the completion job and a second worker can race without ever double-applying or un-cancelling a request.
/// </summary>
public interface IMfaResetRequestRepository
{
    /// <summary>The request that owns this cancel-token hash (any state), or null. Read-only.</summary>
    Task<MfaResetRequest?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default);

    /// <summary>The user's open (Pending or Processing) request, or null. Read-only.</summary>
    Task<MfaResetRequest?> GetOpenForUserAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>How many requests the user made since <paramref name="since"/> (any state).</summary>
    Task<int> CountSinceAsync(Guid userId, DateTimeOffset since, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves a new request. False when the user already has an open one (the unique index on open requests rejected it),
    /// so two simultaneous requests still leave exactly one.
    /// </summary>
    Task<bool> TryAddAsync(MfaResetRequest request, CancellationToken cancellationToken = default);

    /// <summary>Pending to Cancelled in one conditional UPDATE. False when it is no longer Pending (already resolved, or the job claimed it).</summary>
    Task<bool> TryCancelAsync(Guid requestId, DateTimeOffset now, string reason, CancellationToken cancellationToken = default);

    /// <summary>Ids of requests whose delay has passed and that nobody holds: Pending and due, or Processing with an expired lease (a crashed worker).</summary>
    Task<List<Guid>> GetDueIdsAsync(DateTimeOffset now, int take, CancellationToken cancellationToken = default);

    /// <summary>Atomically claims a due request (to Processing, lease until <paramref name="leaseUntil"/>). False when it is not due or another worker holds it.</summary>
    Task<bool> TryClaimAsync(Guid requestId, DateTimeOffset now, DateTimeOffset leaseUntil, CancellationToken cancellationToken = default);

    /// <summary>The claimed request's current row, read-only.</summary>
    Task<MfaResetRequest?> GetByIdAsync(Guid requestId, CancellationToken cancellationToken = default);

    /// <summary>Processing to <paramref name="status"/> (Completed or Cancelled) with the reason. False when the row was not Processing.</summary>
    Task<bool> TryResolveAsync(Guid requestId, MfaResetRequestStatus status, DateTimeOffset now, string reason, CancellationToken cancellationToken = default);

    /// <summary>Deletes finished requests resolved before <paramref name="before"/>; returns how many.</summary>
    Task<int> PurgeResolvedBeforeAsync(DateTimeOffset before, CancellationToken cancellationToken = default);
}
