namespace Core.Application.Common.Interfaces;

/// <summary>What <see cref="IIdempotencyStore.TryBeginAsync"/> found.</summary>
public enum IdempotencyOutcome
{
    /// <summary>Run the request, then complete or release the record.</summary>
    Started,

    /// <summary>Same key and same request already finished: replay the stored answer.</summary>
    Replay,

    /// <summary>A different request used this key (409).</summary>
    KeyReused,

    /// <summary>The first request is still running (409).</summary>
    InProgress,
}

/// <summary>The decision for one request, with the stored answer when it is a replay.</summary>
public sealed record IdempotencyClaim(
    IdempotencyOutcome Outcome,
    Guid RecordId,
    int ResponseStatus = 0,
    string? ResponseContentType = null,
    byte[]? ResponseBody = null,
    Guid LeaseId = default);

/// <summary>
/// The durable store behind the <c>Idempotency-Key</c> middleware (S0.11). PostgreSQL, because the claim must be
/// atomic and survive a restart: a unique index decides which of two parallel requests runs. Never throws for a lost race.
/// </summary>
public interface IIdempotencyStore
{
    /// <summary>
    /// Claims the key for this (user, gym, route) or reports what holds it. A repeat while the first request runs, or
    /// with a different <paramref name="requestHash"/>, never starts. An expired record or an expired lease is taken over.
    /// </summary>
    Task<IdempotencyClaim> TryBeginAsync(
        Guid userId, Guid workspaceId, string route, Guid key, string requestHash, CancellationToken cancellationToken = default);

    /// <summary>
    /// Stores the 2xx answer of a started request so repeats replay it. Does nothing when another request has taken the
    /// key over since (<paramref name="leaseId"/> is no longer the current one).
    /// </summary>
    Task CompleteAsync(
        Guid recordId, Guid leaseId, int status, string? contentType, byte[] body, CancellationToken cancellationToken = default);

    /// <summary>
    /// Keeps a started request claimed until the record expires, for an action that succeeded but whose answer could not
    /// be stored: repeats then get InProgress and never run. Does nothing when <paramref name="leaseId"/> is no longer the current one.
    /// </summary>
    Task HoldAsync(Guid recordId, Guid leaseId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Forgets a started request (it failed, or its answer is not storable) so the key can be used again. Does nothing
    /// when <paramref name="leaseId"/> is no longer the current one.
    /// </summary>
    Task ReleaseAsync(Guid recordId, Guid leaseId, CancellationToken cancellationToken = default);
}
