using MediatR;
using Core.Application.Common;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Booking.Contracts;
using Core.Application.Features.Gyms.Contracts;
using DomainBookingStatus = Core.Domain.Bookings.BookingStatus;

namespace Core.Application.Features.Booking.Queries.GetBookings;

public sealed class GetBookingsQueryHandler(
    ICallerContextService callerContextService,
    IBookingQueryRepository bookings,
    IGymTimeZoneProvider timeZones) : IRequestHandler<GetBookingsQuery, Result<PagedResponse<StaffBookingDto>>>
{
    public async Task<Result<PagedResponse<StaffBookingDto>>> Handle(GetBookingsQuery query, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<PagedResponse<StaffBookingDto>>.Failure(callerResult.Error);

        var zone = await timeZones.GetAsync(callerResult.Value!.WorkspaceId, cancellationToken);
        if (!zone.IsSuccess)
            return Result<PagedResponse<StaffBookingDto>>.Failure(zone.Error);

        var page = PageRequest.From(query.Page, query.PageSize);
        DomainBookingStatus? status = query.Status is null ? null : Enum.Parse<DomainBookingStatus>(query.Status.ToString()!);
        var filter = new StaffBookingFilter(
            status,
            query.From is { } f ? GymTime.LocalDayRangeUtc(f, zone.Value!).StartUtc : null,
            query.To is { } t ? GymTime.LocalDayRangeUtc(t, zone.Value!).EndUtc : null,
            query.ServiceId, query.SessionId, query.UserId, PageRequest.NormalizeSearch(query.Search));

        var (rows, total) = await bookings.ListAsync(filter, DateTimeOffset.UtcNow, page, cancellationToken);
        var items = rows.Select(r => ToDto(r, zone.Value!)).ToList();
        return Result<PagedResponse<StaffBookingDto>>.Success(PagedResponse<StaffBookingDto>.Create(items, page, total));
    }

    private static StaffBookingDto ToDto(StaffBookingRow r, TimeZoneInfo zone)
    {
        var local = GymTime.ToLocal(r.StartsAt, zone);
        var hasCoach = r.CoachFirstName is not null || r.CoachLastName is not null || r.CoachUsername is not null;
        return new StaffBookingDto(
            r.Id,
            Enum.Parse<BookingStatus>(r.Status.ToString()),
            new MemberRef(r.MemberUserId, SessionRules.CoachName(r.MemberFirstName, r.MemberLastName, r.MemberUsername), r.MemberAvatarUrl),
            r.ServiceName,
            r.StartsAt,
            local.Date,
            local.Time,
            hasCoach ? SessionRules.CoachName(r.CoachFirstName, r.CoachLastName, r.CoachUsername) : null,
            r.Note,
            r.DeciderFirstName is null && r.DeciderLastName is null && r.DeciderUsername is null
                ? null : SessionRules.CoachName(r.DeciderFirstName, r.DeciderLastName, r.DeciderUsername),
            r.DecidedAt);
    }
}
