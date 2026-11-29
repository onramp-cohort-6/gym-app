namespace Core.Application.Common.Interfaces;

/// <summary>
/// Runtime health of outbound email (S9). The one-time-code and test sends report here; after
/// <see cref="Threshold"/> failures in a row the service counts as failing, and the email
/// verification gate is automatically suspended (nobody can be locked out by a mail that cannot
/// arrive) until a send succeeds again. Process-local by design: it reflects what THIS instance
/// just saw and is never persisted.
/// </summary>
public interface IEmailServiceHealth
{
    const int Threshold = 3;

    bool IsFailing { get; }
    DateTimeOffset? FailingSince { get; }
    void RecordSuccess();

    /// <summary>Returns true exactly when this failure tipped the service into the failing state (raise the alert once).</summary>
    bool RecordFailure();
}
