namespace Core.Application.Common.Notifications;

/// <summary>
/// A push provider (Firebase) refused or failed to deliver one message. <see cref="IsTokenInvalid"/> means the
/// provider said the device token itself is no longer valid (unregistered or malformed): the delivery service
/// then deletes that device. Derives from <see cref="InvalidOperationException"/> so older callers that catch
/// that type keep working. The message never contains the token or the provider's raw response.
/// </summary>
public sealed class PushSendException(string message, bool isTokenInvalid, bool isTransient, int? httpStatus = null, string? providerCode = null, Exception? inner = null)
    : InvalidOperationException(message, inner)
{
    /// <summary>True when the provider says this registration token will never work again.</summary>
    public bool IsTokenInvalid { get; } = isTokenInvalid;

    /// <summary>True when a later attempt may succeed (rate limit, provider outage, network error).</summary>
    public bool IsTransient { get; } = isTransient;

    public int? HttpStatus { get; } = httpStatus;

    /// <summary>The provider's own error code (FCM: <c>UNREGISTERED</c>, <c>INVALID_ARGUMENT</c>, ...), when one was returned.</summary>
    public string? ProviderCode { get; } = providerCode;
}
