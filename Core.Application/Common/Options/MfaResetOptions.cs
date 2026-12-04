namespace Core.Application.Common.Options;

/// <summary>Settings of the delayed self-service MFA reset by email (<c>MfaReset:*</c>, Plan.md Phase 8).</summary>
public sealed class MfaResetOptions
{
    public const string SectionName = "MfaReset";

    /// <summary>Lowest delay the platform accepts: the owner always has at least a day to cancel.</summary>
    public const int MinDelayHours = 24;

    /// <summary>Highest delay the platform accepts.</summary>
    public const int MaxDelayHours = 72;

    /// <summary>Hours between the request and the moment the reset is applied. Clamped to 24-72, so a mistyped
    /// value can never shorten the owner's window to cancel.</summary>
    public int DelayHours { get; init; } = MinDelayHours;

    /// <summary>Requests per user in a rolling 24 hours (any outcome); further ones are ignored silently, so the owner's
    /// mailbox cannot be flooded by repeated request-and-cancel cycles.</summary>
    public int MaxRequestsPerDay { get; init; } = 3;

    /// <summary>How long the completion job holds a claimed request before another worker may take it over.</summary>
    public int ClaimLeaseSeconds { get; init; } = 120;

    /// <summary>Completed and cancelled requests are deleted after this many days; 0 keeps them forever.</summary>
    public int RetentionDays { get; init; } = 90;

    /// <summary>The effective delay: <see cref="DelayHours"/> clamped to 24-72 hours.</summary>
    public TimeSpan Delay => TimeSpan.FromHours(Math.Clamp(DelayHours, MinDelayHours, MaxDelayHours));
}
