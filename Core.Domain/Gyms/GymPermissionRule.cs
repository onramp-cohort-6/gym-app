using Core.Domain.Identity;

namespace Core.Domain.Gyms;

/// <summary>
/// The one rule that keeps a Personal workspace from acting as a gym: its role grants no gym permission, so no
/// gym route behind a permission opens and the session cannot reach the staff dashboard. Platform admins hold
/// every catalog permission on their identity and are not passed through here.
/// </summary>
public static class GymPermissionRule
{
    /// <summary>The permissions a role really grants inside <paramref name="workspace"/>.</summary>
    public static List<string> Apply(IEnumerable<string> rolePermissions, Workspace workspace) =>
        workspace.IsGym
            ? rolePermissions.ToList()
            : rolePermissions.Where(p => !PermissionCatalog.Gym.Contains(p)).ToList();
}
