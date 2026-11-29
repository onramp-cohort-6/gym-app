using Core.Application.Common.Features;
using MediatR;
using Core.Application.Common;

namespace Core.Application.Features.Notifications.Commands.MarkAllNotificationsRead;

[RequiresFeature(FeatureRegistry.Keys.NotificationsInbox)]
public sealed record MarkAllNotificationsReadCommand : IRequest<Result>;
