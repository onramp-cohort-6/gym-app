using Core.Application.Common.Features;
using MediatR;
using Core.Application.Common;

namespace Core.Application.Features.Notifications.Queries.GetSentNotificationById;

[RequiresFeature(FeatureRegistry.Keys.NotificationsSent)]
public sealed record GetSentNotificationByIdQuery(Guid NotificationId) : IRequest<Result<SentNotificationDetailResponse>>;
