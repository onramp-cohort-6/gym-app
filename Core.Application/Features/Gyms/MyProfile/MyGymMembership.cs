using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Application.Features.Gyms.MyProfile;

/// <summary>Who may use the <c>/me</c> gym routes: a person with their own membership in the session gym.</summary>
internal static class MyGymMembership
{
    public static async Task<Result<WorkspaceMembership>> GetAsync(
        ICallerContextService callerContextService,
        IWorkspaceMembershipRepository workspaceMembershipRepository,
        CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<WorkspaceMembership>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var notAMember = Error.NotFound("Member.NotFound", "You are not a member of this gym.");

        // A key or a support session is not a person with a profile, even when its user also has a membership.
        if (caller.IsApiKey || caller.IsSupportSession)
            return Result<WorkspaceMembership>.Failure(notAMember);

        var membership = await workspaceMembershipRepository.GetAsync(caller.UserId, caller.WorkspaceId, cancellationToken);
        if (membership is null)
            return Result<WorkspaceMembership>.Failure(notAMember);

        // A Personal workspace (made at sign-up) is not a gym.
        if (membership.Workspace.Kind != WorkspaceKind.Managed)
            return Result<WorkspaceMembership>.Failure(Error.NotFound("Gym.NotFound", "Join a gym first."));

        return Result<WorkspaceMembership>.Success(membership);
    }
}
