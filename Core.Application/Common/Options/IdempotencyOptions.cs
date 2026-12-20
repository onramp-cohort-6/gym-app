namespace Core.Application.Common.Options;

/// <summary>Bound from the <c>Idempotency</c> section (env: <c>Idempotency__TtlHours</c>, ...).</summary>
public sealed class IdempotencyOptions
{
    public const string SectionName = "Idempotency";

    /// <summary>How long a key is remembered (covers retries and an offline queue).</summary>
    public int TtlHours { get; set; } = 24;

    /// <summary>How long a running first request owns its key before a repeat may take over.</summary>
    public int LockSeconds { get; set; } = 60;

    /// <summary>Largest request body hashed and largest response stored, in bytes.</summary>
    public int MaxBodyBytes { get; set; } = 64 * 1024;
}
