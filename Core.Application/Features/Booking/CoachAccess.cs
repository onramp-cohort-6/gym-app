using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Application.Features.Booking;

/// <summary>
/// Who may see or change a coach's hours and time off: <c>services.manage</c> for any coach,
/// <c>availability.manage</c> for the caller's own. Permission is checked first, so a caller without it learns nothing
/// about who is a coach.
/// </summary>
internal static class CoachAccess
{
    public static Error NotAllowed => Error.Forbidden("Availability.NotAllowed", "You cannot manage this coach's availability.");

    public static async Task<Result<CallerContext>> ForCoachAsync(
        ICallerContextService callerContextService, ICoachRepository coaches, Guid coachUserId, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return callerResult;
        var caller = callerResult.Value!;

        var allowed = caller.PermissionNames.Contains(PermissionCatalog.Names.ServicesManage)
            || (caller.UserId == coachUserId && caller.PermissionNames.Contains(PermissionCatalog.Names.AvailabilityManage));
        if (!allowed)
            return Result<CallerContext>.Failure(NotAllowed);

        if (!await coaches.IsActiveCoachAsync(caller.WorkspaceId, coachUserId, cancellationToken))
            return Result<CallerContext>.Failure(Error.NotFound("Member.NotFound", "Coach not found."));

        return callerResult;
    }
}
