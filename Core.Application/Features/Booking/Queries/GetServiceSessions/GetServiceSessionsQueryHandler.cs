using MediatR;
using Core.Application.Common;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Booking.Contracts;
using Core.Application.Features.Gyms.Contracts;
using Core.Domain.Identity;

namespace Core.Application.Features.Booking.Queries.GetServiceSessions;

public sealed class GetServiceSessionsQueryHandler(
    ICallerContextService callerContextService,
    IGymServiceRepository serviceRepository,
    ISessionRepository sessions,
    IGymTimeZoneProvider timeZones) : IRequestHandler<GetServiceSessionsQuery, Result<ListResponse<ServiceSessionDto>>>
{
    private const int MaxDays = 31;

    public async Task<Result<ListResponse<ServiceSessionDto>>> Handle(GetServiceSessionsQuery query, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<ListResponse<ServiceSessionDto>>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        // The service first, so another gym's id and an inactive service read the same as a missing one.
        var service = await serviceRepository.GetAsync(query.ServiceId, cancellationToken);
        if (service is null || (!service.IsActive && !caller.PermissionNames.Contains(PermissionCatalog.Names.ServicesManage)))
            return Result<ListResponse<ServiceSessionDto>>.Failure(ServiceErrors.NotFound);

        if (query.To < query.From || query.To.DayNumber - query.From.DayNumber + 1 > MaxDays)
            return Result<ListResponse<ServiceSessionDto>>.Failure(Error.Validation("Session.RangeTooLong", "Ask for at most 31 days."));

        var zone = await timeZones.GetAsync(caller.WorkspaceId, cancellationToken);
        if (!zone.IsSuccess)
            return Result<ListResponse<ServiceSessionDto>>.Failure(zone.Error);

        var from = GymTime.LocalDayRangeUtc(query.From, zone.Value!).StartUtc;
        var to = GymTime.LocalDayRangeUtc(query.To, zone.Value!).EndUtc;
        var rows = await sessions.ListForMemberAsync(service.Id, from, to, query.CoachUserId, caller.UserId, cancellationToken);

        var items = rows.Select(m => SessionRules.ToMemberDto(
            m, zone.Value!,
            m.Row.Session.CoachUserId is { } id
                ? new MemberRef(id, SessionRules.CoachName(m.Row.CoachFirstName, m.Row.CoachLastName, m.Row.CoachUsername), m.Row.CoachAvatarUrl)
                : null)).ToList();
        return Result<ListResponse<ServiceSessionDto>>.Success(new ListResponse<ServiceSessionDto>(items));
    }
}
