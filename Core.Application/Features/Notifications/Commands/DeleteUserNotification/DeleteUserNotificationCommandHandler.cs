using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Notifications.Commands.DeleteUserNotification;

public sealed class DeleteUserNotificationCommandHandler(
    ICallerContextService callerContextService,
    INotificationRepository notificationRepository) : IRequestHandler<DeleteUserNotificationCommand, Result>
{
    public async Task<Result> Handle(DeleteUserNotificationCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var callerId = callerResult.Value!.UserId;

        var userNotification = await notificationRepository.GetUserNotificationAsync(
            request.UserNotificationId, callerId, cancellationToken);

        if (userNotification is null)
            return Result.Failure(Error.NotFound("Notifications.NotFound", "Notification not found."));

        notificationRepository.Remove(userNotification);
        await notificationRepository.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
