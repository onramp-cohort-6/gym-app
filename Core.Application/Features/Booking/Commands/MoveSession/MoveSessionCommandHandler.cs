using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Notifications;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Booking.Contracts;
using Core.Application.Features.Gyms.Contracts;
using Core.Domain.Bookings;
using Core.Domain.Notifications;
using DomainBooking = Core.Domain.Bookings.Booking;
using DomainBookingStatus = Core.Domain.Bookings.BookingStatus;

namespace Core.Application.Features.Booking.Commands.MoveSession;

public sealed class MoveSessionCommandHandler(
    ICallerContextService callerContextService,
    IGymServiceRepository services,
    ISessionRepository sessions,
    ICoachRepository coaches,
    IGymTimeZoneProvider timeZones,
    IGymNotifier notifier,
    ILogger<MoveSessionCommandHandler> logger,
    IActivityLogService activityLogService) : IRequestHandler<MoveSessionCommand, Result<StaffSessionDto>>
{
    public async Task<Result<StaffSessionDto>> Handle(MoveSessionCommand command, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<StaffSessionDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;
        var request = command.Request;

        // Not tracked: only to learn the coach, space and service. The tracked copy is read inside the lock.
        var peek = await sessions.PeekSessionAsync(command.Id, cancellationToken);
        if (peek is null)
            return Result<StaffSessionDto>.Failure(SessionRules.NotFound);
        var notEditable = SessionErrors.CheckEditable(peek);
        if (notEditable is not null)
            return Result<StaffSessionDto>.Failure(notEditable);

        var service = await services.GetAsync(peek.ServiceId, cancellationToken);
        var zone = await timeZones.GetAsync(caller.WorkspaceId, cancellationToken);
        if (service is null || !zone.IsSuccess)
            return Result<StaffSessionDto>.Failure(zone.IsSuccess ? ServiceErrors.NotFound : zone.Error);

        var start = GymTime.ToUtc(request.LocalDate, request.StartTime, zone.Value!);
        if (!start.IsSuccess)
            return Result<StaffSessionDto>.Failure(start.Error);

        var coachUserId = request.CoachUserId ?? peek.CoachUserId;
        var spaceId = request.SpaceId ?? peek.SpaceId;
        var length = peek.EndsAt - peek.StartsAt;
        var now = DateTimeOffset.UtcNow;

        // The session row is locked first (a booking waits for the move and the other way round), then the new coach and space.
        var moved = await sessions.RunExclusiveAsync(caller.WorkspaceId, coachUserId, spaceId, [command.Id], async () =>
        {
            var current = await sessions.GetSessionAsync(command.Id, cancellationToken);
            if (current is null)
                return Result<Moved>.Failure(SessionRules.NotFound);
            var locked = SessionErrors.CheckEditable(current);
            if (locked is not null)
                return Result<Moved>.Failure(locked);

            var check = await SessionRules.CheckAsync(
                caller.WorkspaceId, service.RequiresCoach, coachUserId, spaceId, start.Value, start.Value + length,
                zone.Value!, now, current.Id, coaches, sessions, cancellationToken);
            if (!check.IsSuccess)
                return Result<Moved>.Failure(check.Error);

            var open = await sessions.ListOpenBookingsAsync([current.Id], cancellationToken);
            var taken = await sessions.CountTakenAsync(current.Id, cancellationToken);
            var capacity = request.Capacity ?? current.Capacity;
            if (capacity < taken)
                return Result<Moved>.Failure(Error.Conflict(
                    "Session.CapacityBelowBooked", "The capacity is lower than the places already taken."));

            // A check-in proves attendance for its own day only: a booking marked early goes back when the session changes day.
            if (GymTime.ToLocal(current.StartsAt, zone.Value!).Date != request.LocalDate)
            {
                foreach (var booking in open.Where(b => b.Status == DomainBookingStatus.Attended))
                {
                    booking.Status = DomainBookingStatus.Approved;
                    booking.CheckInId = null;
                }
            }

            current.StartsAt = start.Value;
            current.EndsAt = start.Value + length;
            current.CoachUserId = coachUserId;
            current.SpaceId = spaceId;
            current.Capacity = capacity;
            await sessions.SaveChangesAsync(cancellationToken);
            return Result<Moved>.Success(new Moved(current, open, taken));
        }, cancellationToken);
        if (!moved.IsSuccess)
            return Result<StaffSessionDto>.Failure(moved.Error);

        var current = moved.Value!.Session;
        await activityLogService.LogAsync(caller.UserId, caller.WorkspaceId, "Session", current.Id, "Moved",
            cancellationToken: cancellationToken);

        // The notifier (M10.1-B) writes the in-app row and sends the push; call it after the save.
        var members = moved.Value!.Open.Select(b => b.MemberUserId).Distinct().ToList();
        if (request.NotifyMembers && members.Count > 0)
        {
            await notifier.TryAsync(new GymNotification(
                caller.WorkspaceId, members, NotificationType.Info, "Session moved", "Your session has a new time.", "Session", current.Id),
                logger, $"Session {current.Id} move", cancellationToken);
        }

        MemberRef? coach = null;
        if (coachUserId is { } coachId)
            (await SessionRules.CoachRefsAsync(caller.WorkspaceId, coaches, cancellationToken)).TryGetValue(coachId, out coach);
        var spaceName = spaceId is { } id ? (await sessions.GetSpaceAsync(id, cancellationToken))?.Name : null;
        var booked = moved.Value!.Taken;
        return Result<StaffSessionDto>.Success(SessionRules.ToDto(current, zone.Value!, coach, spaceName, booked));
    }

    private sealed record Moved(Session Session, List<DomainBooking> Open, int Taken);
}
