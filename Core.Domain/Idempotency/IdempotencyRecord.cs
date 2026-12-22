using Core.Domain.Common;

namespace Core.Domain.Idempotency;

/// <summary>Where one idempotent request is in its life.</summary>
public enum IdempotencyState
{
    /// <summary>The first request holds the key and is still running (see <see cref="IdempotencyRecord.LockedUntil"/>).</summary>
    InProgress = 0,

    /// <summary>The first request finished with a 2xx answer, which is stored and replayed.</summary>
    Completed = 1,
}

/// <summary>
/// The stored outcome of one request that carried an <c>Idempotency-Key</c> (S0.11). The unique index over user, gym,
/// route and key is the lock: the first insert wins, repeats see this row. A lease while in progress, the saved 2xx
/// answer once completed, deleted after <see cref="ExpiresAt"/>. Only 2xx answers are kept.
/// </summary>
public sealed class IdempotencyRecord : Entity
{
    /// <summary>The caller (<c>sub</c> claim).</summary>
    public Guid UserId { get; set; }

    /// <summary>The session gym (<c>workspace_id</c> claim).</summary>
    public Guid WorkspaceId { get; set; }

    /// <summary>HTTP method and route template, e.g. <c>POST api/v1/check-ins</c>.</summary>
    public string Route { get; set; } = string.Empty;

    /// <summary>The client's key (a UUID).</summary>
    public Guid Key { get; set; }

    /// <summary>SHA-256 (hex) of method, path, query and body.</summary>
    public string RequestHash { get; set; } = string.Empty;

    public IdempotencyState State { get; set; }

    public int? ResponseStatus { get; set; }

    public string? ResponseContentType { get; set; }

    public byte[]? ResponseBody { get; set; }

    /// <summary>When the first request claimed the key.</summary>
    public DateTimeOffset StartedAt { get; set; }

    /// <summary>The key is forgotten after this instant.</summary>
    public DateTimeOffset ExpiresAt { get; set; }

    /// <summary>While in progress: after this instant a repeat may take the key over.</summary>
    public DateTimeOffset LockedUntil { get; set; }

    /// <summary>Which request holds the lease now: new on every takeover, and needed to complete or release.</summary>
    public Guid LeaseId { get; set; }
}
