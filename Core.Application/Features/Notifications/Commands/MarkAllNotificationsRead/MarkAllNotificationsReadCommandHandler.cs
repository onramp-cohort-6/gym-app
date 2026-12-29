using MediatR;
using Microsoft.EntityFrameworkCore;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Notifications.Commands.MarkAllNotificationsRead;

public sealed class MarkAllNotificationsReadCommandHandler(
    ICallerContextService callerContextService,
    IApplicationDbContext dbContext,
    INotificationPusher notificationPusher) : IRequestHandler<MarkAllNotificationsReadCommand, Result>
{
    public async Task<Result> Handle(MarkAllNotificationsReadCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var callerId = callerResult.Value!.UserId;
        var workspaceId = callerResult.Value!.WorkspaceId;

        var now = DateTimeOffset.UtcNow;

        await dbContext.UserNotifications
            .Where(un => un.UserId == callerId
                && (un.WorkspaceId == null || un.WorkspaceId == workspaceId)
                && !un.IsRead && !un.IsArchived)
            .ExecuteUpdateAsync(s => s
                .SetProperty(un => un.IsRead, true)
                .SetProperty(un => un.ReadAt, now),
                cancellationToken);

        await notificationPusher.PushUnreadCountAsync(callerId, 0, cancellationToken);

        return Result.Success();
    }
}
