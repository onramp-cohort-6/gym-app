using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Booking.Contracts;
using Core.Domain.Bookings;
using Core.Domain.Notifications;
using DomainBooking = Core.Domain.Bookings.Booking;
using DomainBookingStatus = Core.Domain.Bookings.BookingStatus;
using DomainSessionStatus = Core.Domain.Bookings.SessionStatus;

namespace Core.Application.Features.Booking.Commands.SetBookingStatus;

public sealed class SetBookingStatusCommandHandler(
    ICallerContextService callerContextService,
    ISessionRepository sessions,
    IGymNotifier notifier,
    IActivityLogService activityLogService,
    ILogger<SetBookingStatusCommandHandler> logger) : IRequestHandler<SetBookingStatusCommand, Result<BookingDecisionDto>>
{
    private static readonly Error NotFound = Error.NotFound("Booking.NotFound", "Booking not found.");

    public async Task<Result<BookingDecisionDto>> Handle(SetBookingStatusCommand command, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<BookingDecisionDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;
        var target = Enum.Parse<DomainBookingStatus>(command.Request.Status.ToString());

        // Not tracked: only to learn the session. Everything is read again inside the lock.
        var peek = await sessions.PeekBookingAsync(command.Id, cancellationToken);
        if (peek is null)
            return Result<BookingDecisionDto>.Failure(NotFound);

        var now = DateTimeOffset.UtcNow;

        // The session row is locked first, like booking, lowering the capacity and cancelling: they all run in turn.
        var moved = await sessions.RunExclusiveAsync(caller.WorkspaceId, null, null, [peek.SessionId], async () =>
        {
            var booking = await sessions.GetBookingAsync(command.Id, cancellationToken);
            var session = booking is null ? null : await sessions.GetSessionAsync(booking.SessionId, cancellationToken);
            if (booking is null || session is null)
                return Result<(DomainBooking, DomainBookingStatus)>.Failure(NotFound);

            var from = booking.Status;
            var started = session.StartsAt <= now;
            if (!BookingMoveRules.IsAllowed(from, target, started))
                return Result<(DomainBooking, DomainBookingStatus)>.Failure(Error.Conflict(
                    "Booking.InvalidStatusMove", $"A booking cannot move from {from} to {target}."));

            if (BookingMoveRules.NeedsFreePlace(from, target))
            {
                // Only a NEW request needs a scheduled session that has not started. An attendance correction
                // (NoShow back to Attended) must still work after the session ended or was marked Done.
                if (from == DomainBookingStatus.Requested && (session.Status != DomainSessionStatus.Scheduled || started))
                    return Result<(DomainBooking, DomainBookingStatus)>.Failure(
                        Error.Conflict("Session.NotBookable", "This session cannot take a new place."));
                if (await sessions.CountTakenAsync(session.Id, cancellationToken) >= session.Capacity)
                    return Result<(DomainBooking, DomainBookingStatus)>.Failure(
                        Error.Conflict("Booking.SessionFull", "This session is full."));
            }

            booking.Status = target;
            booking.DecidedByUserId = caller.UserId;
            booking.DecidedAt = now;
            booking.Note = string.IsNullOrWhiteSpace(command.Request.Note) ? null : command.Request.Note.Trim();
            await sessions.SaveChangesAsync(cancellationToken);
            return Result<(DomainBooking, DomainBookingStatus)>.Success((booking, from));
        }, cancellationToken);
        if (!moved.IsSuccess)
            return Result<BookingDecisionDto>.Failure(moved.Error);

        var (saved, previous) = moved.Value;
        await activityLogService.LogAsync(caller.UserId, caller.WorkspaceId, "Booking", saved.Id, "StatusChanged",
            System.Text.Json.JsonSerializer.Serialize(new { from = previous.ToString(), to = target.ToString() }), cancellationToken);

        // The notifier (M10.1-B) writes the in-app row and sends the push; call it after the save.
        var message = Message(previous, target);
        if (message is { } text)
        {
            // The move is already saved: a failing notifier must never turn it into an error for staff.
            try
            {
                await notifier.NotifyAsync(new GymNotification(
                    caller.WorkspaceId, [saved.MemberUserId], text.Type, text.Title, text.Body, "Booking", saved.Id), cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Booking {BookingId} moved to {Status} but the member could not be notified", saved.Id, target);
            }
        }

        return Result<BookingDecisionDto>.Success(new BookingDecisionDto(saved.Id, command.Request.Status, saved.DecidedAt));
    }

    /// <summary>
    /// Approval, rejection, accepting the member's cancel request and a cancellation by staff tell the member;
    /// attendance corrections and keeping a booking do not. The notification types are severities, so Success fits
    /// the accepted cancel request.
    /// </summary>
    private static (NotificationType Type, string Title, string Body)? Message(DomainBookingStatus from, DomainBookingStatus to) => (from, to) switch
    {
        (DomainBookingStatus.CancelRequested, DomainBookingStatus.Cancelled) => (NotificationType.Success, "Cancellation accepted", "Your cancellation request was accepted."),
        (DomainBookingStatus.Requested, DomainBookingStatus.Approved) => (NotificationType.Success, "Booking approved", "Your booking was approved."),
        (DomainBookingStatus.Requested, DomainBookingStatus.Rejected) => (NotificationType.Warning, "Booking declined", "Your booking request was declined."),
        (_, DomainBookingStatus.Cancelled) => (NotificationType.Warning, "Booking cancelled", "Your booking was cancelled by the gym."),
        _ => null,
    };
}
