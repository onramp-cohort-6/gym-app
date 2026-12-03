using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Common.Authorization;

/// <summary>
/// The one definition of "may act as an admin of THIS organisation": the platform admin; or an
/// active Admin-level member (level 1) of it; or, inside a support session, the acting role being
/// Admin-level in that very organisation. A support session never inherits the real user's own
/// memberships — its reach is exactly the chosen role in the chosen organisation.
/// </summary>
public static class WorkspaceAdminGuard
{
    public static async Task<bool> IsAdminAsync(
        CallerContext caller,
        Guid workspaceId,
        IWorkspaceMembershipRepository workspaceMembershipRepository,
        CancellationToken cancellationToken)
    {
        // An API key (Phase 13) is never an admin of anything, whoever created it.
        if (caller.IsApiKey)
            return false;

        if (caller.IsPlatformAdmin)
            return true;

        if (caller.IsSupportSession)
            return caller.WorkspaceId == workspaceId && caller.RoleLevel <= 1;

        var membership = await workspaceMembershipRepository.GetAsync(caller.UserId, workspaceId, cancellationToken);
        return membership is { IsActive: true } && membership.Role.Level <= 1;
    }
}
