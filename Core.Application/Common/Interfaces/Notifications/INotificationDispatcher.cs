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
}
