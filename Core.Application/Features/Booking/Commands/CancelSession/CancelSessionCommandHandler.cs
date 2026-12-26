using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Booking.Contracts;
using Core.Domain.Notifications;
using DomainSessionStatus = Core.Domain.Bookings.SessionStatus;

namespace Core.Application.Features.Booking.Commands.CancelSession;

public sealed class CancelSessionCommandHandler(
    ICallerContextService callerContextService,
    ISessionRepository sessions,
    IGymNotifier notifier,
    IActivityLogService activityLogService) : IRequestHandler<CancelSessionCommand, Result<SessionCancelledDto>>
{
    public async Task<Result<SessionCancelledDto>> Handle(CancelSessionCommand command, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<SessionCancelledDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var session = await sessions.GetSessionAsync(command.Id, cancellationToken);
        if (session is null)
            return Result<SessionCancelledDto>.Failure(SessionRules.NotFound);
        var notEditable = SessionErrors.CheckEditable(session);
        if (notEditable is not null)
            return Result<SessionCancelledDto>.Failure(notEditable);

        var cancelled = await SessionRules.CancelBookingsAsync([session], caller.UserId, DateTimeOffset.UtcNow, sessions, cancellationToken);
        await sessions.SaveChangesAsync(cancellationToken);

        await activityLogService.LogAsync(caller.UserId, caller.WorkspaceId, "Session", session.Id, "Cancelled",
            cancellationToken: cancellationToken);

        // Until M10.1-B (#174) the notifier only logs: members are not really told yet.
        var members = cancelled.Select(b => b.MemberUserId).Distinct().ToList();
        if (command.Request.NotifyMembers && members.Count > 0)
        {
            await notifier.NotifyAsync(new GymNotification(
                caller.WorkspaceId, members, NotificationType.Warning, "Session cancelled",
                string.IsNullOrWhiteSpace(command.Request.Reason) ? "Your session was cancelled." : command.Request.Reason.Trim(),
                "Session", session.Id), cancellationToken);
        }

        return Result<SessionCancelledDto>.Success(new SessionCancelledDto(session.Id, SessionStatus.Cancelled, cancelled.Count));
    }
}
