using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Notifications.Queries.GetSentNotificationById;

public sealed class GetSentNotificationByIdQueryHandler(
    ICallerContextService callerContextService,
    INotificationRepository notificationRepository,
    INotificationQueryRepository queryRepository) : IRequestHandler<GetSentNotificationByIdQuery, Result<SentNotificationDetailResponse>>
{
    public async Task<Result<SentNotificationDetailResponse>> Handle(GetSentNotificationByIdQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<SentNotificationDetailResponse>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var notification = await notificationRepository.GetByIdAsync(request.NotificationId, cancellationToken);
        if (notification is null || notification.IsDeleted)
            return Result<SentNotificationDetailResponse>.Failure(
                Error.NotFound("Notifications.NotFound", "Notification not found."));

        if (!caller.IsPlatformAdmin && notification.CreatedByUserId != caller.UserId)
            return Result<SentNotificationDetailResponse>.Failure(
                Error.Forbidden("Notifications.NotOwner", "You can only view notifications you sent yourself."));

        var detail = await queryRepository.GetSentByIdAsync(request.NotificationId, cancellationToken);
        if (detail is null)
            return Result<SentNotificationDetailResponse>.Failure(
                Error.NotFound("Notifications.NotFound", "Notification not found."));

        return Result<SentNotificationDetailResponse>.Success(detail);
    }
}
