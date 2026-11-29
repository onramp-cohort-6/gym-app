using Core.Application.Common.Features;
using MediatR;
using Core.Application.Common;

namespace Core.Application.Features.Notifications.Commands.ArchiveNotification;

[RequiresFeature(FeatureRegistry.Keys.NotificationsInbox)]
public sealed record ArchiveNotificationCommand(Guid UserNotificationId) : IRequest<Result>;
