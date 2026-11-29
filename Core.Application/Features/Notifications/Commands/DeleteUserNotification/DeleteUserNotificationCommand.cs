using Core.Application.Common.Features;
using MediatR;
using Core.Application.Common;

namespace Core.Application.Features.Notifications.Commands.DeleteUserNotification;

[RequiresFeature(FeatureRegistry.Keys.NotificationsInbox)]
public sealed record DeleteUserNotificationCommand(Guid UserNotificationId) : IRequest<Result>;
