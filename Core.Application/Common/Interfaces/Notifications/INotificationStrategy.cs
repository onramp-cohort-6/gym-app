using Core.Domain.Identity;

namespace Core.Application.Common.Interfaces.Notifications;

/// <summary>
/// One delivery channel for MFA one-time codes (and, potentially, other transactional
/// messages). There is deliberately no strategy for <see cref="MfaChannel.Totp"/> — TOTP codes
/// are computed locally against the user's secret, never dispatched. See
/// <see cref="INotificationDispatcher"/> for how that's enforced.
/// </summary>
public interface INotificationStrategy
{
    MfaChannel Channel { get; }

    Task<Result> SendAsync(string recipient, string subject, string body, CancellationToken cancellationToken);
}
