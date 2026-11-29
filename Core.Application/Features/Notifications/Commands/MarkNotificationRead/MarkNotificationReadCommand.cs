using Core.Application.Common.Features;
using MediatR;
using Core.Application.Common;

namespace Core.Application.Features.Notifications.Commands.MarkNotificationRead;

[RequiresFeature(FeatureRegistry.Keys.NotificationsInbox)]
public sealed record MarkNotificationReadCommand(Guid UserNotificationId) : IRequest<Result>;
