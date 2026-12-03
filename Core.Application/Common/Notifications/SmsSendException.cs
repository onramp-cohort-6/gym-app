namespace Core.Application.Common.Notifications;

/// <summary>
/// An SMS send that the provider (or the network) did not complete. Derives from <see cref="InvalidOperationException"/> so callers
/// that catch the general exception keep working, and adds <see cref="IsTransient"/> ("try again later" versus "this number will
/// never work"). The message is already sanitised: no credentials, no raw provider body, no phone number.
/// </summary>
public sealed class SmsSendException(string message, bool isTransient, int? httpStatus = null, string? providerCode = null, Exception? inner = null)
    : InvalidOperationException(message, inner)
{
    /// <summary>True when a later attempt may succeed (rate limit, provider outage, network error, timeout).</summary>
    public bool IsTransient { get; } = isTransient;

    public int? HttpStatus { get; } = httpStatus;

    /// <summary>The provider's own error code (Twilio: 21211, 30006, ...), when one was returned.</summary>
    public string? ProviderCode { get; } = providerCode;
}
