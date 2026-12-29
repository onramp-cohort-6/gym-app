using Core.Application.Common;
using Core.Application.Common.Interfaces;

namespace Core.Application.Features.Gyms;

/// <summary>
/// Who may use <c>/me/join-requests</c>: a signed-in person acting as themselves. The session workspace does not matter
/// (a Personal one included), because every query is by the caller's user id.
/// </summary>
internal static class JoinRequestCaller
{
    public static async Task<Result<CallerContext>> GetAsync(ICallerContextService callerContextService, CancellationToken cancellationToken)
    {
        var caller = await callerContextService.GetAsync(cancellationToken);
        if (caller.IsSuccess && (caller.Value!.IsApiKey || caller.Value.IsSupportSession))
            return Result<CallerContext>.Failure(Error.Forbidden("Gym.JoinNotAllowed", "This credential cannot join a gym."));
        return caller;
    }
}
