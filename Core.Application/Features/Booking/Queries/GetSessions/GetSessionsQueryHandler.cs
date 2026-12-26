using MediatR;
using Core.Application.Common;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Booking.Contracts;
using Core.Application.Features.Gyms.Contracts;
using DomainSessionStatus = Core.Domain.Bookings.SessionStatus;

namespace Core.Application.Features.Booking.Queries.GetSessions;

public sealed class GetSessionsQueryHandler(
    ICallerContextService callerContextService,
    ISessionRepository sessions,
    IGymTimeZoneProvider timeZones) : IRequestHandler<GetSessionsQuery, Result<ListResponse<StaffSessionDto>>>
{
    private const int MaxDays = 31;

    public async Task<Result<ListResponse<StaffSessionDto>>> Handle(GetSessionsQuery query, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<ListResponse<StaffSessionDto>>.Failure(callerResult.Error);

        if (query.To < query.From || query.To.DayNumber - query.From.DayNumber + 1 > MaxDays)
            return Result<ListResponse<StaffSessionDto>>.Failure(Error.Validation("Session.RangeTooLong", "Ask for at most 31 days."));

        var zone = await timeZones.GetAsync(callerResult.Value!.WorkspaceId, cancellationToken);
        if (!zone.IsSuccess)
            return Result<ListResponse<StaffSessionDto>>.Failure(zone.Error);

        var from = GymTime.LocalDayRangeUtc(query.From, zone.Value!).StartUtc;
        var to = GymTime.LocalDayRangeUtc(query.To, zone.Value!).EndUtc;
        DomainSessionStatus? status = query.Status is null ? null : Enum.Parse<DomainSessionStatus>(query.Status.ToString()!);
        var rows = await sessions.ListStaffAsync(from, to, query.ServiceId, query.CoachUserId, query.SpaceId, status, cancellationToken);

        var items = rows.Select(r => SessionRules.ToDto(
            r.Session, zone.Value!,
            r.Session.CoachUserId is { } id
                ? new MemberRef(id, SessionRules.CoachName(r.CoachFirstName, r.CoachLastName, r.CoachUsername), r.CoachAvatarUrl)
                : null,
            r.SpaceName, r.Booked)).ToList();
        return Result<ListResponse<StaffSessionDto>>.Success(new ListResponse<StaffSessionDto>(items));
    }
}
