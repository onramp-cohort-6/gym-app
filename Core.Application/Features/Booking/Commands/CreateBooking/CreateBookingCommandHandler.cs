using MediatR;
using Core.Application.Common;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Booking.Contracts;
using Core.Domain.Identity;
using DomainBooking = Core.Domain.Bookings.Booking;
using DomainBookingSource = Core.Domain.Bookings.BookingSource;
using DomainBookingStatus = Core.Domain.Bookings.BookingStatus;
using DomainSessionStatus = Core.Domain.Bookings.SessionStatus;

namespace Core.Application.Features.Booking.Commands.CreateBooking;

public sealed class CreateBookingCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository memberships,
    IGymServiceRepository services,
    ISessionRepository sessions,
    ICoachRepository coaches,
    IGymTimeZoneProvider timeZones,
    IActivityLogService activityLogService) : IRequestHandler<CreateBookingCommand, Result<BookingCreatedDto>>
{
    private static readonly Error NotBookable = Error.Conflict("Session.NotBookable", "This session cannot be booked.");

    public async Task<Result<BookingCreatedDto>> Handle(CreateBookingCommand command, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<BookingCreatedDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        // A key or a support session is not a member asking for a place.
        if (caller.IsApiKey || caller.IsSupportSession)
            return Result<BookingCreatedDto>.Failure(Error.Forbidden("Booking.NotAllowed", "Only a member can book a session."));

        var membership = await memberships.GetAsync(caller.UserId, caller.WorkspaceId, cancellationToken);
        if (membership is null)
            return Result<BookingCreatedDto>.Failure(Error.NotFound("Member.NotFound", "You are not a member of this gym."));
        if (membership.Workspace.Kind != WorkspaceKind.Managed)
            return Result<BookingCreatedDto>.Failure(Error.NotFound("Gym.NotFound", "Join a gym first."));

        var zone = await timeZones.GetAsync(caller.WorkspaceId, cancellationToken);
        if (!zone.IsSuccess)
            return Result<BookingCreatedDto>.Failure(zone.Error);

        var request = command.Request;
        if (await sessions.PeekSessionAsync(request.SessionId, cancellationToken) is null)
            return Result<BookingCreatedDto>.Failure(SessionRules.NotFound);

        var now = DateTimeOffset.UtcNow;

        // The session row is locked first: a booking, an approval, a capacity change and a cancel of one session run in turn,
        // so two members cannot both take the last place. The session is read (and tracked) only after the lock.
        var booked = await sessions.RunExclusiveAsync(caller.WorkspaceId, null, null, [request.SessionId], async () =>
        {
            var session = await sessions.GetSessionAsync(request.SessionId, cancellationToken);
            if (session is null)
                return Result<(DomainBooking, Core.Domain.Bookings.Session, Core.Domain.Bookings.Service)>.Failure(SessionRules.NotFound);

            // The membership is read again here and kept locked until the commit: staff removing this member at the same moment
            // either run first (no booking) or wait for this one and then cancel it with the member's other future bookings.
            if (!await memberships.IsActiveMemberLockedAsync(caller.WorkspaceId, caller.UserId, cancellationToken))
                return Result<(DomainBooking, Core.Domain.Bookings.Session, Core.Domain.Bookings.Service)>.Failure(
                    Error.Unauthorized("Auth.WorkspaceAccessRevoked", "You are no longer a member of this gym."));
            var service = await services.GetAsync(session.ServiceId, cancellationToken);
            if (service is null || !service.IsActive || session.Status != DomainSessionStatus.Scheduled || session.StartsAt <= now)
                return Result<(DomainBooking, Core.Domain.Bookings.Session, Core.Domain.Bookings.Service)>.Failure(NotBookable);

            // Attended is not in the database's unique index, so this check must run under the session row lock.
            if (await sessions.HasOpenBookingAsync(session.Id, caller.UserId, cancellationToken))
                return Result<(DomainBooking, Core.Domain.Bookings.Session, Core.Domain.Bookings.Service)>.Failure(
                    Error.Conflict("Booking.AlreadyBooked", "You already have a booking for this session."));

            // Full for a new request too: a Requested booking takes no place, but nobody may ask once approved ones fill the session.
            if (await sessions.CountTakenAsync(session.Id, cancellationToken) >= session.Capacity)
                return Result<(DomainBooking, Core.Domain.Bookings.Session, Core.Domain.Bookings.Service)>.Failure(
                    Error.Conflict("Booking.SessionFull", "This session is full."));

            var booking = new DomainBooking
            {
                Id = Guid.NewGuid(), WorkspaceId = caller.WorkspaceId, SessionId = session.Id, MemberUserId = caller.UserId,
                Status = service.RequiresApproval ? DomainBookingStatus.Requested : DomainBookingStatus.Approved,
                DecidedAt = service.RequiresApproval ? null : now,
                Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
                Source = command.FromCoach ? DomainBookingSource.AiCoach : DomainBookingSource.Member,
            };
            sessions.Add(booking);
            await sessions.SaveChangesAsync(cancellationToken);
            return Result<(DomainBooking, Core.Domain.Bookings.Session, Core.Domain.Bookings.Service)>.Success((booking, session, service));
        }, cancellationToken);
        if (!booked.IsSuccess)
            return Result<BookingCreatedDto>.Failure(booked.Error);

        var (created, bookedSession, bookedService) = booked.Value;
        string? coachName = null;
        if (bookedSession.CoachUserId is { } coachId
            && (await SessionRules.CoachRefsAsync(caller.WorkspaceId, coaches, cancellationToken)).TryGetValue(coachId, out var coach))
            coachName = coach.DisplayName;
        var spaceName = bookedSession.SpaceId is { } spaceId ? (await sessions.GetSpaceAsync(spaceId, cancellationToken))?.Name : null;
        var local = GymTime.ToLocal(bookedSession.StartsAt, zone.Value!);

        await activityLogService.LogAsync(caller.UserId, caller.WorkspaceId, "Booking", created.Id,
            created.Status == DomainBookingStatus.Approved ? "Approved" : "Requested", cancellationToken: cancellationToken);

        return Result<BookingCreatedDto>.Success(new BookingCreatedDto(
            created.Id, Enum.Parse<BookingStatus>(created.Status.ToString()),
            new BookingSessionSummaryDto(bookedSession.Id, bookedService.Name, bookedSession.StartsAt, local.Date, local.Time, coachName, spaceName)));
    }
}
