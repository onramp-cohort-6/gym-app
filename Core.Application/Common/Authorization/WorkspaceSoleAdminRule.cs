using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Application.Common.Authorization;

/// <summary>
/// The sole-admin invariant shared by <c>UpdateWorkspaceMemberRoleCommandHandler</c> and
/// <c>UpdateUserCommandHandler</c>: demoting a workspace's only active Admin (level &lt;= 1)
/// must be refused, whichever endpoint attempts it. Evaluate against the tracked member list —
/// <see cref="IWorkspaceMembershipRepository.GetByWorkspaceIdAsync"/> already returns it with
/// Roles loaded.
/// </summary>
public static class WorkspaceSoleAdminRule
{
    /// <summary>
    /// Returns the <c>Workspace.SoleAdmin</c> conflict when moving <paramref name="target"/> to
    /// a role above level 1 would leave the workspace with no active Admin; null otherwise.
    /// </summary>
    public static Error? DemotionViolation(IReadOnlyCollection<WorkspaceMembership> members, WorkspaceMembership target, int newRoleLevel)
    {
        var targetIsCurrentlyAdmin = target.IsActive && target.Role.Level <= 1;
        var otherActiveAdmins = members.Count(m => m.UserId != target.UserId && m.IsActive && m.Role.Level <= 1);
        return targetIsCurrentlyAdmin && newRoleLevel > 1 && otherActiveAdmins == 0
            ? Error.Conflict(
                "Workspace.SoleAdmin",
                "This is the workspace's only admin — promote someone else to Admin first.")
            : null;
    }
}
