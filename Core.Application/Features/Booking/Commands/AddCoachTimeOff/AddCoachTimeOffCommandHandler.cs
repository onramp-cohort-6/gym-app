using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Booking.Contracts;
using Core.Domain.Bookings;

namespace Core.Application.Features.Booking.Commands.AddCoachTimeOff;

public sealed class AddCoachTimeOffCommandHandler(
    ICallerContextService callerContextService,
    ICoachRepository coaches,
    IActivityLogService activityLogService) : IRequestHandler<AddCoachTimeOffCommand, Result<TimeOffDto>>
{
    public async Task<Result<TimeOffDto>> Handle(AddCoachTimeOffCommand request, CancellationToken cancellationToken)
    {
        var access = await CoachAccess.ForCoachAsync(callerContextService, coaches, request.CoachUserId, cancellationToken);
        if (!access.IsSuccess)
            return Result<TimeOffDto>.Failure(access.Error);
        var caller = access.Value!;

        if (request.EndsAt <= request.StartsAt)
            return Result<TimeOffDto>.Failure(Error.Validation("TimeOff.InvalidRange", "Time off must end after it starts."));

        var timeOff = new CoachTimeOff
        {
            Id = Guid.NewGuid(), WorkspaceId = caller.WorkspaceId, CoachUserId = request.CoachUserId,
            StartsAt = request.StartsAt.ToUniversalTime(), EndsAt = request.EndsAt.ToUniversalTime(),
            Reason = string.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim(),
        };
        coaches.Add(timeOff);
        await coaches.SaveChangesAsync(cancellationToken);

        await activityLogService.LogAsync(
            caller.UserId, caller.WorkspaceId, "CoachTimeOff", timeOff.Id, "Added", null, cancellationToken);

        return Result<TimeOffDto>.Success(new TimeOffDto(timeOff.Id, timeOff.StartsAt, timeOff.EndsAt, timeOff.Reason));
    }
}
