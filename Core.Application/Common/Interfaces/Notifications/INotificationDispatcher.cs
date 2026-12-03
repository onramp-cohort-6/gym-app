using Core.Domain.Identity;

namespace Core.Application.Common.Interfaces.Notifications;

/// <summary>
/// Resolves the right <see cref="INotificationStrategy"/> for a channel and dispatches through
/// it. Rejects <see cref="MfaChannel.Totp"/> immediately (before any strategy lookup) since
/// TOTP is never dispatched — see <see cref="INotificationStrategy"/>.
/// </summary>
public interface INotificationDispatcher
{
    Task<Result> DispatchAsync(MfaChannel channel, string recipient, string subject, string body, CancellationToken cancellationToken);

    /// <summary>
    /// Same strategy lookup for an ordinary notification (the notification outbox), but gated on the channel's
    /// <c>Notification*</c> capability — the service being active — instead of the MFA channel switch.
    /// A provider failure still throws from the strategy; the caller classifies it.
    /// </summary>
    Task<Result> DispatchNotificationAsync(MfaChannel channel, string recipient, string subject, string body, CancellationToken cancellationToken);
}
