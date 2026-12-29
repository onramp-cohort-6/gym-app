using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Notifications;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Booking.Contracts;
using Core.Domain.Notifications;
using Core.Domain.Bookings;
using SessionStatus = Core.Application.Features.Booking.Contracts.SessionStatus;

namespace Core.Application.Features.Booking.Commands.CancelSession;

public sealed class CancelSessionCommandHandler(
    ICallerContextService callerContextService,
    ISessionRepository sessions,
    IGymNotifier notifier,
    IActivityLogService activityLogService,
    ILogger<CancelSessionCommandHandler> logger) : IRequestHandler<CancelSessionCommand, Result<SessionCancelledDto>>
{
    public async Task<Result<SessionCancelledDto>> Handle(CancelSessionCommand command, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<SessionCancelledDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        // Not tracked: the session row is locked first, then read again inside the lock.
        if (await sessions.PeekSessionAsync(command.Id, cancellationToken) is null)
            return Result<SessionCancelledDto>.Failure(SessionRules.NotFound);

        var done = await sessions.RunExclusiveAsync(caller.WorkspaceId, null, null, [command.Id], async () =>
        {
            var current = await sessions.GetSessionAsync(command.Id, cancellationToken);
            if (current is null)
                return Result<(Session Session, List<Core.Domain.Bookings.Booking> Cancelled)>.Failure(SessionRules.NotFound);
            var notEditable = SessionErrors.CheckEditable(current);
            if (notEditable is not null)
                return Result<(Session Session, List<Core.Domain.Bookings.Booking> Cancelled)>.Failure(notEditable);

            var bookings = await SessionRules.CancelBookingsAsync([current], caller.UserId, DateTimeOffset.UtcNow, sessions, cancellationToken);
            await sessions.SaveChangesAsync(cancellationToken);
            return Result<(Session Session, List<Core.Domain.Bookings.Booking> Cancelled)>.Success((current, bookings));
        }, cancellationToken);
        if (!done.IsSuccess)
            return Result<SessionCancelledDto>.Failure(done.Error);
        var session = done.Value.Session;
        var cancelled = done.Value.Cancelled;

        await activityLogService.LogAsync(caller.UserId, caller.WorkspaceId, "Session", session.Id, "Cancelled",
            cancellationToken: cancellationToken);

        // The notifier (M10.1-B) writes the in-app row and sends the push; call it after the save.
        var members = cancelled.Select(b => b.MemberUserId).Distinct().ToList();
        if (command.Request.NotifyMembers && members.Count > 0)
        {
            await notifier.TryAsync(new GymNotification(
                caller.WorkspaceId, members, NotificationType.Warning, "Session cancelled",
                string.IsNullOrWhiteSpace(command.Request.Reason) ? "Your session was cancelled." : command.Request.Reason.Trim(),
                "Session", session.Id), logger, $"Session {session.Id} cancel", cancellationToken);
        }

        return Result<SessionCancelledDto>.Success(new SessionCancelledDto(session.Id, SessionStatus.Cancelled, cancelled.Count));
    }
}
