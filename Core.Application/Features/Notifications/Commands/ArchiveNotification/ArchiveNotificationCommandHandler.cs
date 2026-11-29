using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Notifications.Commands.ArchiveNotification;

public sealed class ArchiveNotificationCommandHandler(
    ICallerContextService callerContextService,
    INotificationRepository notificationRepository) : IRequestHandler<ArchiveNotificationCommand, Result>
{
    public async Task<Result> Handle(ArchiveNotificationCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var callerId = callerResult.Value!.UserId;

        var userNotification = await notificationRepository.GetUserNotificationAsync(
            request.UserNotificationId, callerId, cancellationToken);

        if (userNotification is null)
            return Result.Failure(Error.NotFound("Notifications.NotFound", "Notification not found."));

        if (!userNotification.IsArchived)
        {
            userNotification.IsArchived = true;
            await notificationRepository.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }
}
