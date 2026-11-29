using Core.Application.Common.Features;
using MediatR;
using Core.Application.Common;
using Core.Domain.Notifications;

namespace Core.Application.Features.Notifications.Commands.SendNotification;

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
    DateTimeOffset? ExpiresAt) : IRequest<Result<Guid>>;
