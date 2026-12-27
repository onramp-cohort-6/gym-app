using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Application.Common.Authorization;

/// <summary>
/// Whether a person could open the staff dashboard in a gym: the answer the gym switcher and the no-access screen need
/// before a switch. It is the same rule the access token follows: a platform admin holds every permission anywhere; anyone
/// else needs a role that grants <c>dashboard.access</c> in a gym (Managed workspace), because a Personal workspace
/// grants no gym permission (<c>GymPermissionRule</c>).
/// </summary>
public static class DashboardAccess
{
    /// <summary>The ids among <paramref name="roleIds"/> whose role grants <c>dashboard.access</c>; one cached lookup per distinct role.</summary>
    public static async Task<HashSet<Guid>> RolesGrantingAsync(
        IUserRepository userRepository, IEnumerable<Guid> roleIds, CancellationToken cancellationToken)
    {
        var granting = new HashSet<Guid>();
        foreach (var roleId in roleIds.Distinct())
        {
            var names = await userRepository.GetPermissionNamesByRoleIdAsync(roleId, cancellationToken);
            if (names.Contains(PermissionCatalog.Names.DashboardAccess, StringComparer.OrdinalIgnoreCase))
                granting.Add(roleId);
        }

        return granting;
    }

    /// <summary>The flag for one membership. <paramref name="isPlatformAdmin"/> is the PERSON the list is about, never the caller.</summary>
    public static bool Has(bool isPlatformAdmin, WorkspaceKind kind, Guid roleId, ISet<Guid> rolesGranting) =>
        isPlatformAdmin || (kind == WorkspaceKind.Managed && rolesGranting.Contains(roleId));
}
