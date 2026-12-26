using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Booking.Contracts;

namespace Core.Application.Features.Booking.Queries.GetCoachAvailability;

public sealed class GetCoachAvailabilityQueryHandler(ICallerContextService callerContextService, ICoachRepository coaches)
    : IRequestHandler<GetCoachAvailabilityQuery, Result<CoachAvailabilityDto>>
{
    public async Task<Result<CoachAvailabilityDto>> Handle(GetCoachAvailabilityQuery request, CancellationToken cancellationToken)
    {
        var access = await CoachAccess.ForCoachAsync(callerContextService, coaches, request.CoachUserId, cancellationToken);
        if (!access.IsSuccess)
            return Result<CoachAvailabilityDto>.Failure(access.Error);

        var weekly = await coaches.ListWeeklyAsync(request.CoachUserId, cancellationToken);
        var timeOff = await coaches.ListTimeOffAsync(request.CoachUserId, cancellationToken);
        return Result<CoachAvailabilityDto>.Success(new CoachAvailabilityDto(
            CoachSlots.Ordered(weekly.Select(a => new AvailabilitySlotDto(a.DayOfWeek, a.StartTime, a.EndTime))),
            timeOff.Select(t => new TimeOffDto(t.Id, t.StartsAt, t.EndsAt, t.Reason)).ToList()));
    }
}
