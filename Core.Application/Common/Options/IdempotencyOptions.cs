namespace Core.Application.Common.Options;

/// <summary>Bound from the <c>Idempotency</c> section (env: <c>Idempotency__TtlHours</c>, ...).</summary>
public sealed class IdempotencyOptions
{
    public const string SectionName = "Idempotency";

    /// <summary>How long a key is remembered. 24 hours covers retries and an offline queue and keeps the table small.</summary>
    public int TtlHours { get; set; } = 24;

    /// <summary>How long a running first request owns its key before a repeat may take over (a crashed request must not block the key forever).</summary>
    public int LockSeconds { get; set; } = 60;

    /// <summary>Largest request body that is hashed, and largest response that is stored (bytes). Above it the request is refused (413) or the key released.</summary>
    public int MaxBodyBytes { get; set; } = 64 * 1024;
}
