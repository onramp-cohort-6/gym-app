using Core.Application.Common.Features;
using MediatR;
using Core.Application.Common;
using Core.Domain.Notifications;

namespace Core.Application.Features.Notifications.Queries.GetNotifications;

[RequiresFeature(FeatureRegistry.Keys.NotificationsInbox)]
public sealed record GetNotificationsQuery(
    string? Filter,
    NotificationType? Type,
    int Page = 1,
    int PageSize = 20) : IRequest<Result<NotificationPageResponse>>;
