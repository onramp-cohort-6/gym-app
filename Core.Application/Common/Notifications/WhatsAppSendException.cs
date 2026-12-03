namespace Core.Application.Common.Notifications;

/// <summary>
/// A WhatsApp send that the provider (or the network) did not complete. It derives from <see cref="InvalidOperationException"/>
/// so older callers that catch the general exception keep working, and adds what the outbox needs to choose between "try again
/// later" and "give up": <see cref="IsTransient"/>. The message is already sanitised (no credentials, no raw provider body).
/// </summary>
public sealed class WhatsAppSendException(string message, bool isTransient, int? httpStatus = null, string? providerCode = null, Exception? inner = null)
    : InvalidOperationException(message, inner)
{
    /// <summary>True when a later attempt may succeed (rate limit, provider outage, network error, timeout).</summary>
    public bool IsTransient { get; } = isTransient;

    public int? HttpStatus { get; } = httpStatus;

    /// <summary>The provider's own error code (Twilio: 21211, 63016, ...), when one was returned.</summary>
    public string? ProviderCode { get; } = providerCode;
}
