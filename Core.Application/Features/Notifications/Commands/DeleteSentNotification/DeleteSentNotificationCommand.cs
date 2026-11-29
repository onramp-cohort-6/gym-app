using Core.Application.Common.Features;
using MediatR;
using Core.Application.Common;

namespace Core.Application.Features.Notifications.Commands.DeleteSentNotification;

[RequiresFeature(FeatureRegistry.Keys.NotificationsSent)]
public sealed record DeleteSentNotificationCommand(Guid NotificationId) : IRequest<Result>;
