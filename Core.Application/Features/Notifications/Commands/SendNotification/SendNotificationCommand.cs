using Core.Application.Common.Features;
using Core.Application.Common.Policy;
using MediatR;
using Core.Application.Common;
using Core.Domain.Notifications;

namespace Core.Application.Features.Notifications.Commands.SendNotification;

/// <summary>
/// Sends a notification: always to the in-app inbox, and over WhatsApp when the <see cref="NotificationChannel.WhatsApp"/> flag is
/// set (refused with 403 <c>Feature.Disabled</c> while the WhatsApp service is not active). Email and SMS flags are stored but not delivered yet.
/// </summary>
[RequiresFeature(FeatureRegistry.Keys.NotificationsCompose)]
public sealed record SendNotificationCommand(
    string Title,
    string Body,
    NotificationType Type,
    string? Icon,
    string? Link,
    string? Metadata,
    NotificationChannel Channels,
    NotificationTargeting Targeting,
    DateTimeOffset? ScheduledAt,
    DateTimeOffset? ExpiresAt) : IRequest<Result<Guid>>, ICapabilityRequest
{
    /// <inheritdoc />
    public Capability? GetRequiredCapability() =>
        Channels.HasFlag(NotificationChannel.WhatsApp) ? Capability.NotificationWhatsApp : null;
}
