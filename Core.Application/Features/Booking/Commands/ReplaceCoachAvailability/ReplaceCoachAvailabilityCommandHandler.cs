using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Booking.Contracts;
using Core.Domain.Bookings;

namespace Core.Application.Features.Booking.Commands.ReplaceCoachAvailability;

public sealed class ReplaceCoachAvailabilityCommandHandler(
    ICallerContextService callerContextService,
    ICoachRepository coaches,
    IActivityLogService activityLogService) : IRequestHandler<ReplaceCoachAvailabilityCommand, Result<WeeklyAvailabilityDto>>
{
    public async Task<Result<WeeklyAvailabilityDto>> Handle(ReplaceCoachAvailabilityCommand request, CancellationToken cancellationToken)
    {
        var access = await CoachAccess.ForCoachAsync(callerContextService, coaches, request.CoachUserId, cancellationToken);
        if (!access.IsSuccess)
            return Result<WeeklyAvailabilityDto>.Failure(access.Error);
        var caller = access.Value!;

        var slots = CoachSlots.Ordered(request.Weekly);
        if (slots.Any(s => s.EndTime <= s.StartTime))
            return Result<WeeklyAvailabilityDto>.Failure(Error.Validation("Availability.InvalidRange", "Each block must end after it starts."));

        // Ordered by day then start, so an overlap shows up between neighbours. Touching blocks are fine.
        if (slots.Zip(slots.Skip(1)).Any(p => p.First.DayOfWeek == p.Second.DayOfWeek && p.Second.StartTime < p.First.EndTime))
            return Result<WeeklyAvailabilityDto>.Failure(Error.Validation("Availability.Overlap", "Blocks on the same day must not overlap."));

        var rows = slots.Select(s => new CoachAvailability
        {
            Id = Guid.NewGuid(), WorkspaceId = caller.WorkspaceId, CoachUserId = request.CoachUserId,
            DayOfWeek = s.DayOfWeek, StartTime = s.StartTime, EndTime = s.EndTime,
        }).ToList();
        await coaches.ReplaceWeeklyAsync(caller.WorkspaceId, request.CoachUserId, rows, cancellationToken);

        await activityLogService.LogAsync(
            caller.UserId, caller.WorkspaceId, "CoachAvailability", request.CoachUserId, "Updated", null, cancellationToken);

        return Result<WeeklyAvailabilityDto>.Success(new WeeklyAvailabilityDto(slots));
    }
}
