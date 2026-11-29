using Core.Application.Common.Features;
using MediatR;
using Core.Application.Common;

namespace Core.Application.Features.Notifications.Queries.GetUnreadCount;

[RequiresFeature(FeatureRegistry.Keys.NotificationsInbox)]
public sealed record GetUnreadCountQuery : IRequest<Result<int>>;
