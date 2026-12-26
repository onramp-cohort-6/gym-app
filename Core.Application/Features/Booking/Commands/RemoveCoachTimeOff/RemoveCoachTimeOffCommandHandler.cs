using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Booking.Commands.RemoveCoachTimeOff;

public sealed class RemoveCoachTimeOffCommandHandler(
    ICallerContextService callerContextService,
    ICoachRepository coaches,
    IActivityLogService activityLogService) : IRequestHandler<RemoveCoachTimeOffCommand, Result>
{
    public async Task<Result> Handle(RemoveCoachTimeOffCommand request, CancellationToken cancellationToken)
    {
        var access = await CoachAccess.ForCoachAsync(callerContextService, coaches, request.CoachUserId, cancellationToken);
        if (!access.IsSuccess)
            return Result.Failure(access.Error);
        var caller = access.Value!;

        var timeOff = await coaches.FindTimeOffAsync(request.CoachUserId, request.TimeOffId, cancellationToken);
        if (timeOff is null)
            return Result.Failure(Error.NotFound("TimeOff.NotFound", "Time off not found."));

        coaches.Remove(timeOff);
        await coaches.SaveChangesAsync(cancellationToken);

        await activityLogService.LogAsync(
            caller.UserId, caller.WorkspaceId, "CoachTimeOff", timeOff.Id, "Removed", null, cancellationToken);

        return Result.Success();
    }
}
