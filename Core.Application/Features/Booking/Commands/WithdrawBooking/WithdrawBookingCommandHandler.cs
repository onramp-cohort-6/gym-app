using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Booking.Contracts;
using DomainBookingStatus = Core.Domain.Bookings.BookingStatus;
using DomainSessionStatus = Core.Domain.Bookings.SessionStatus;

namespace Core.Application.Features.Booking.Commands.WithdrawBooking;

public sealed class WithdrawBookingCommandHandler(
    ICallerContextService callerContextService,
    ISessionRepository sessions,
    IActivityLogService activityLogService) : IRequestHandler<WithdrawBookingCommand, Result<BookingStateDto>>
{
    private static readonly Error NotAllowed = Error.Conflict("Booking.WithdrawNotAllowed", "Only a request that is still waiting can be withdrawn.");

    public async Task<Result<BookingStateDto>> Handle(WithdrawBookingCommand command, CancellationToken cancellationToken)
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

        var now = DateTimeOffset.UtcNow;
        // The session row first, like every write that changes a booking of that session; the booking is read again under the lock.
        var result = await sessions.RunExclusiveAsync(caller.WorkspaceId, null, null, [peek.SessionId], async () =>
        {
            var booking = await sessions.GetBookingAsync(command.Id, cancellationToken);
            if (booking is null || booking.MemberUserId != caller.UserId)
                return Result<BookingStateDto>.Failure(BookingErrors.NotFound);
            var session = await sessions.GetSessionAsync(booking.SessionId, cancellationToken);
            if (booking.Status != DomainBookingStatus.Requested || session is null
                || session.Status != DomainSessionStatus.Scheduled || session.StartsAt <= now)
                return Result<BookingStateDto>.Failure(NotAllowed);

            booking.Status = DomainBookingStatus.Withdrawn;
            await sessions.SaveChangesAsync(cancellationToken);
            return Result<BookingStateDto>.Success(new BookingStateDto(booking.Id, BookingStatus.Withdrawn));
        }, cancellationToken);
        if (!result.IsSuccess)
            return result;

        await activityLogService.LogAsync(caller.UserId, caller.WorkspaceId, "Booking", command.Id, "Withdrawn", cancellationToken: cancellationToken);
        return result;
    }
}
