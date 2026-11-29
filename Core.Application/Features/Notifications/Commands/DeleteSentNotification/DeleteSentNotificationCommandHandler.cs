using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Application.Features.Notifications.Commands.DeleteSentNotification;

public sealed class DeleteSentNotificationCommandHandler(
    ICallerContextService callerContextService,
    INotificationRepository notificationRepository,
    INotificationPusher notificationPusher,
    ILogger<DeleteSentNotificationCommandHandler> logger) : IRequestHandler<DeleteSentNotificationCommand, Result>
{
    public async Task<Result> Handle(DeleteSentNotificationCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (!caller.PermissionNames.Contains(PermissionCatalog.Names.NotificationsManage))
            return Result.Failure(Error.Forbidden("Notifications.Forbidden",
                "You do not have permission to delete notifications."));

        var notification = await notificationRepository.GetByIdAsync(request.NotificationId, cancellationToken);
        if (notification is null || notification.IsDeleted)
            return Result.Failure(Error.NotFound("Notifications.NotFound", "Notification not found."));

        if (!caller.IsPlatformAdmin && notification.CreatedByUserId != caller.UserId)
            return Result.Failure(Error.Forbidden("Notifications.NotOwner",
                "You can only delete notifications you sent yourself."));

        var recipientUserIds = await notificationRepository.GetRecipientUserIdsAsync(
            request.NotificationId, cancellationToken);

        notification.IsDeleted = true;
        await notificationRepository.SaveChangesAsync(cancellationToken);

        foreach (var userId in recipientUserIds)
        {
            await notificationPusher.PushDeletedAsync(userId, request.NotificationId, cancellationToken);
        }

        logger.LogInformation(
            "Notification {NotificationId} soft-deleted by {CallerId}, pushed deletion to {Count} recipients",
            request.NotificationId, caller.UserId, recipientUserIds.Count);

        return Result.Success();
    }
}
