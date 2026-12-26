using MediatR;
using Core.Application.Common;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Booking.Contracts;
using DomainBookingStatus = Core.Domain.Bookings.BookingStatus;
using DomainSessionStatus = Core.Domain.Bookings.SessionStatus;

namespace Core.Application.Features.Booking.Queries.GetMyBookings;

public sealed class GetMyBookingsQueryHandler(
    ICallerContextService callerContextService,
    IMyBookingQueryRepository bookings,
    IGymTimeZoneProvider timeZones) : IRequestHandler<GetMyBookingsQuery, Result<CursorPage<MyBookingDto>>>
{
    public async Task<Result<CursorPage<MyBookingDto>>> Handle(GetMyBookingsQuery query, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<CursorPage<MyBookingDto>>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        // A key or a support session is not a person with bookings, even when its user also has a membership.
        if (caller.IsApiKey || caller.IsSupportSession)
            return Result<CursorPage<MyBookingDto>>.Failure(Error.NotFound("Member.NotFound", "You are not a member of this gym."));

        var zone = await timeZones.GetAsync(caller.WorkspaceId, cancellationToken);
        if (!zone.IsSuccess)
            return Result<CursorPage<MyBookingDto>>.Failure(zone.Error);

        MyBookingCursor? after = null;
        if (!string.IsNullOrEmpty(query.Cursor) && CursorCodec.TryDecode(query.Cursor, out var startsAt, out var id))
            after = new MyBookingCursor(startsAt, id);

        var now = DateTimeOffset.UtcNow;
        var take = CursorPage<MyBookingDto>.ClampTake(query.Take);
        var tab = Enum.Parse<MyBookingTab>(query.View.ToString());
        // One extra row tells whether another page follows.
        var rows = await bookings.ListAsync(caller.UserId, tab, now, after, take + 1, cancellationToken);

        var page = rows.Take(take).ToList();
        var items = page.Select(r => ToDto(r, zone.Value!, now)).ToList();
        var next = rows.Count > take ? CursorCodec.Encode(page[^1].StartsAt, page[^1].Id) : null;
        return Result<CursorPage<MyBookingDto>>.Success(new CursorPage<MyBookingDto>(items, next));
    }

    private static MyBookingDto ToDto(MyBookingRow r, TimeZoneInfo zone, DateTimeOffset now)
    {
        var local = GymTime.ToLocal(r.StartsAt, zone);
        var open = r.StartsAt > now && r.SessionStatus == DomainSessionStatus.Scheduled;
        var hasCoach = r.CoachFirstName is not null || r.CoachLastName is not null || r.CoachUsername is not null;
        return new MyBookingDto(
            r.Id,
            Enum.Parse<BookingStatus>(r.Status.ToString()),
            r.ServiceName,
            Enum.Parse<ServiceKind>(r.Kind.ToString()),
            hasCoach ? SessionRules.CoachName(r.CoachFirstName, r.CoachLastName, r.CoachUsername) : null,
            r.SpaceName,
            r.StartsAt,
            local.Date,
            local.Time,
            r.Note,
            CanWithdraw: open && r.Status == DomainBookingStatus.Requested,
            CanCancel: open && r.Status == DomainBookingStatus.Approved);
    }
}
