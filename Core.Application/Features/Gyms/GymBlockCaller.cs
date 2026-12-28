using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Gyms;

/// <summary>What the block routes share: the caller and the check that the session workspace is a gym.</summary>
internal static class GymBlockCaller
{
    public static readonly Error NotAllowed = Error.Forbidden("Block.NotAllowed", "You cannot block or unblock a person of the same or a higher role.");

    public static async Task<Result<CallerContext>> GetAsync(
        ICallerContextService callerContextService, IWorkspaceRepository workspaces, CancellationToken cancellationToken)
    {
        var caller = await callerContextService.GetAsync(cancellationToken);
        if (!caller.IsSuccess)
            return caller;
        var workspace = await workspaces.GetByIdAsync(caller.Value!.WorkspaceId, cancellationToken);
        return workspace is { IsGym: true }
            ? caller
            : Result<CallerContext>.Failure(Error.Forbidden("Gym.NotAGym", "This workspace is not a gym."));
    }
}
