using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Comeback;

/// <summary>The caller, after checking the session workspace is a gym (a Personal workspace keeps <c>notifications.manage</c>).</summary>
internal static class ComebackGym
{
    public static async Task<Result<CallerContext>> CallerAsync(
        ICallerContextService callerContextService, IWorkspaceRepository workspaces, CancellationToken cancellationToken)
    {
        var caller = await callerContextService.GetAsync(cancellationToken);
        if (!caller.IsSuccess)
            return Result<CallerContext>.Failure(caller.Error);
        var workspace = await workspaces.GetByIdAsync(caller.Value!.WorkspaceId, cancellationToken);
        return workspace is { IsGym: true }
            ? caller
            : Result<CallerContext>.Failure(Error.Forbidden("Gym.NotAGym", "This workspace is not a gym."));
    }
}
