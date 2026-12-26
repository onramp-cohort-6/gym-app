using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Application.Common.Authorization;

/// <summary>
/// For gym-admin actions that are decided by role rather than by a permission (join code, gym settings):
/// <see cref="WorkspaceAdminGuard"/> plus "this workspace is a gym". The kind check holds for the platform
/// admin too. Gym handlers behind a starter permission (users.read, users.manage, notifications.manage) need
/// the <see cref="Workspace.IsGym"/> check as well, because a Personal workspace keeps those.
/// </summary>
public static class GymAdminGuard
{
    public static async Task<Result> CheckAsync(
        CallerContext caller,
        Workspace workspace,
        IWorkspaceMembershipRepository workspaceMembershipRepository,
        CancellationToken cancellationToken)
    {
        if (!await WorkspaceAdminGuard.IsAdminAsync(caller, workspace.Id, workspaceMembershipRepository, cancellationToken))
            return Result.Failure(Error.Forbidden("Workspace.NotAdmin", "You must be an admin of this gym."));

        if (!workspace.IsGym)
            return Result.Failure(Error.Forbidden("Gym.NotAGym", "This workspace is not a gym."));

        return Result.Success();
    }
}
