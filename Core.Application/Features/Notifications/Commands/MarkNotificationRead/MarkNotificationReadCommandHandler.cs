using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Notifications.Commands.MarkNotificationRead;

public sealed class MarkNotificationReadCommandHandler(
    ICallerContextService callerContextService,
    INotificationRepository notificationRepository,
    INotificationQueryRepository queryRepository,
    INotificationPusher notificationPusher) : IRequestHandler<MarkNotificationReadCommand, Result>
{
    public async Task<Result> Handle(MarkNotificationReadCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var callerId = callerResult.Value!.UserId;

        var userNotification = await notificationRepository.GetUserNotificationAsync(
            request.UserNotificationId, callerId, cancellationToken);

        if (userNotification is null)
            return Result.Failure(Error.NotFound("Notifications.NotFound", "Notification not found."));

        if (!userNotification.IsRead)
        {
            userNotification.IsRead = true;
            userNotification.ReadAt = DateTimeOffset.UtcNow;
            await notificationRepository.SaveChangesAsync(cancellationToken);
        }

        var newCount = await queryRepository.GetUnreadCountAsync(callerId, callerResult.Value!.WorkspaceId, cancellationToken);
        await notificationPusher.PushUnreadCountAsync(callerId, newCount, cancellationToken);

        return Result.Success();
    }
}
