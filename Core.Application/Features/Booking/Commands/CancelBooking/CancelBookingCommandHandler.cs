using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Booking.Contracts;
using Core.Domain.Gyms;
using DomainBookingStatus = Core.Domain.Bookings.BookingStatus;
using DomainSessionStatus = Core.Domain.Bookings.SessionStatus;

namespace Core.Application.Features.Booking.Commands.CancelBooking;

public sealed class CancelBookingCommandHandler(
    ICallerContextService callerContextService,
    ISessionRepository sessions,
    IGymRepository gyms,
    IActivityLogService activityLogService) : IRequestHandler<CancelBookingCommand, Result<BookingStateDto>>
{
    private static readonly Error NotAllowed = Error.Conflict("Booking.CancelNotAllowed", "This booking cannot be cancelled.");

    public async Task<Result<BookingStateDto>> Handle(CancelBookingCommand command, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<BookingStateDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;
        if (caller.IsApiKey || caller.IsSupportSession)
            return Result<BookingStateDto>.Failure(BookingErrors.NotAllowed);

        // Someone else's booking is the same 404 as a missing one.
        var peek = await sessions.PeekBookingAsync(command.Id, cancellationToken);
        if (peek is null || peek.MemberUserId != caller.UserId)
            return Result<BookingStateDto>.Failure(BookingErrors.NotFound);

        // A gym without a settings row uses the default window.
        var window = TimeSpan.FromHours(
            (await gyms.GetSettingsAsync(caller.WorkspaceId, cancellationToken))?.BookingCancelWindowHours ?? GymSettings.DefaultBookingCancelWindowHours);
        var now = DateTimeOffset.UtcNow;

        var result = await sessions.RunExclusiveAsync(caller.WorkspaceId, null, null, [peek.SessionId], async () =>
        {
            var booking = await sessions.GetBookingAsync(command.Id, cancellationToken);
            if (booking is null || booking.MemberUserId != caller.UserId)
                return Result<(BookingStateDto, DomainBookingStatus)>.Failure(BookingErrors.NotFound);
            var session = await sessions.GetSessionAsync(booking.SessionId, cancellationToken);
            if (booking.Status != DomainBookingStatus.Approved || session is null
                || session.Status != DomainSessionStatus.Scheduled || session.StartsAt <= now)
                return Result<(BookingStateDto, DomainBookingStatus)>.Failure(NotAllowed);

            // More than the window before the start: cancelled at once, the place is free. Inside it: staff decide.
            booking.Status = session.StartsAt - now > window ? DomainBookingStatus.Cancelled : DomainBookingStatus.CancelRequested;
            await sessions.SaveChangesAsync(cancellationToken);
            return Result<(BookingStateDto, DomainBookingStatus)>.Success(
                (new BookingStateDto(booking.Id, Enum.Parse<BookingStatus>(booking.Status.ToString())), booking.Status));
        }, cancellationToken);
        if (!result.IsSuccess)
            return Result<BookingStateDto>.Failure(result.Error);

        await activityLogService.LogAsync(caller.UserId, caller.WorkspaceId, "Booking", command.Id, result.Value.Item2.ToString(), cancellationToken: cancellationToken);
        return Result<BookingStateDto>.Success(result.Value.Item1);
    }
}
