using Core.Domain.Common;

namespace Core.Domain.Identity;

/// <summary>Where one idempotent request is in its life.</summary>
public enum IdempotencyState
{
    /// <summary>The first request holds the key and is still running (see <see cref="IdempotencyRecord.LockedUntil"/>).</summary>
    InProgress = 0,

    /// <summary>The first request finished with a 2xx answer, which is stored and replayed.</summary>
    Completed = 1,
}

/// <summary>
/// The stored outcome of one request that carried an <c>Idempotency-Key</c> (S0.11). The unique index over
/// (<see cref="UserId"/>, <see cref="WorkspaceId"/>, <see cref="Route"/>, <see cref="Key"/>) is the whole lock: the
/// first insert wins and every repeat sees that row. A row is a lease while <see cref="IdempotencyState.InProgress"/>,
/// the saved 2xx answer once <see cref="IdempotencyState.Completed"/>, and gone after <see cref="ExpiresAt"/>
/// (the retention service deletes it). Only 2xx answers are kept; any other result deletes the row so a client can
/// fix the request and retry with the same key.
/// </summary>
public sealed class IdempotencyRecord : Entity
{
    /// <summary>The caller (<c>sub</c> claim). Keys of two users never meet.</summary>
    public Guid UserId { get; set; }

    /// <summary>The session gym (<c>workspace_id</c> claim); the same key in another gym is another request.</summary>
    public Guid WorkspaceId { get; set; }

    /// <summary>HTTP method and route template, e.g. <c>POST api/v1/check-ins</c>.</summary>
    public string Route { get; set; } = string.Empty;

    /// <summary>The client's key (a UUID).</summary>
    public Guid Key { get; set; }

    /// <summary>SHA-256 (hex) of method, path, query and body; a repeat with another value is a key reuse.</summary>
    public string RequestHash { get; set; } = string.Empty;

    public IdempotencyState State { get; set; }

    /// <summary>Status code of the stored answer (2xx), null while in progress.</summary>
    public int? ResponseStatus { get; set; }

    public string? ResponseContentType { get; set; }

    /// <summary>The stored response body, null while in progress.</summary>
    public byte[]? ResponseBody { get; set; }

    /// <summary>When the first request claimed the key. UTC.</summary>
    public DateTimeOffset StartedAt { get; set; }

    /// <summary>The key is forgotten after this instant. UTC.</summary>
    public DateTimeOffset ExpiresAt { get; set; }

    /// <summary>While in progress: the first request is presumed alive until this instant; after it a repeat may take over. UTC.</summary>
    public DateTimeOffset LockedUntil { get; set; }
}
