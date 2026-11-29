using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Notifications.Queries.GetSentNotifications;

public sealed class GetSentNotificationsQueryHandler(
    ICallerContextService callerContextService,
    INotificationQueryRepository queryRepository) : IRequestHandler<GetSentNotificationsQuery, Result<SentNotificationPageResponse>>
{
    public async Task<Result<SentNotificationPageResponse>> Handle(GetSentNotificationsQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<SentNotificationPageResponse>.Failure(callerResult.Error);

        var pageSize = Math.Clamp(request.PageSize, 1, 100);
        var page = Math.Max(request.Page, 1);

        var (items, totalCount) = await queryRepository.GetSentAsync(
            callerResult.Value!.UserId, page, pageSize, cancellationToken);

        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        return Result<SentNotificationPageResponse>.Success(
            new SentNotificationPageResponse(items, totalCount, page, pageSize, totalPages));
    }
}
