using Core.Application.Common.Features;
using MediatR;
using Core.Application.Common;

namespace Core.Application.Features.Notifications.Queries.GetSentNotifications;

[RequiresFeature(FeatureRegistry.Keys.NotificationsSent)]
public sealed record GetSentNotificationsQuery(
    int Page = 1,
    int PageSize = 20) : IRequest<Result<SentNotificationPageResponse>>;
