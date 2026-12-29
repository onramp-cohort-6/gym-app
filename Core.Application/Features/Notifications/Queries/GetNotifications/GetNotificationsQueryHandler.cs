using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Notifications.Queries.GetNotifications;

public sealed class GetNotificationsQueryHandler(
    ICallerContextService callerContextService,
    INotificationQueryRepository queryRepository) : IRequestHandler<GetNotificationsQuery, Result<NotificationPageResponse>>
{
    public async Task<Result<NotificationPageResponse>> Handle(GetNotificationsQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<NotificationPageResponse>.Failure(callerResult.Error);

        var pageSize = Math.Clamp(request.PageSize, 1, 100);
        var page = Math.Max(request.Page, 1);

        var filter = request.Filter?.ToLowerInvariant() switch
        {
            "unread"   => InboxFilter.Unread,
            "archived" => InboxFilter.Archived,
            _          => InboxFilter.All
        };

        var now = DateTimeOffset.UtcNow;

        var (items, totalCount, unreadCount) = await queryRepository.GetInboxAsync(
            callerResult.Value!.UserId, callerResult.Value!.WorkspaceId, filter, request.Type, page, pageSize, now, cancellationToken);

        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        return Result<NotificationPageResponse>.Success(
            new NotificationPageResponse(items, totalCount, unreadCount, page, pageSize, totalPages));
    }
}
