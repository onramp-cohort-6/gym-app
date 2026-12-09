using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Application.Common.Authorization;

/// <summary>Who may create or edit roles and assign their permissions in the session gym.</summary>
public interface IRoleManagementGuard
{
    /// <summary>Success when the caller may manage roles; otherwise a 403 failure with a stable error code.</summary>
    Task<Result> CheckAsync(CallerContext caller, CancellationToken cancellationToken);
}

/// <summary>
/// The platform admin may always manage roles. Anybody else needs the gym's <c>AdminsCanManageRoles</c> policy switch
/// (written by the platform admin, default off, a missing row means off) AND must be a gym admin or hold
/// <c>roles.manage</c>. The seeded Admin role no longer holds <c>roles.manage</c>, so the switch is what opens role
/// management to a gym admin. An API key is never allowed.
/// </summary>
public sealed class RoleManagementGuard(
    IGymRepository gymRepository,
    IWorkspaceMembershipRepository workspaceMembershipRepository) : IRoleManagementGuard
{
    /// <summary>Stable error code when the switch is off for the gym.</summary>
    public const string DisabledCode = "Roles.ManagementDisabled";

    /// <summary>Stable error code when the switch is on but the caller is not a gym admin and lacks roles.manage.</summary>
    public const string NotAllowedCode = "Roles.ManagementNotAllowed";

    public async Task<Result> CheckAsync(CallerContext caller, CancellationToken cancellationToken)
    {
        if (caller.IsApiKey)
            return Result.Failure(Error.Forbidden(NotAllowedCode, "An API key cannot manage roles."));

        if (caller.IsPlatformAdmin)
            return Result.Success();

        var policies = await gymRepository.GetPoliciesAsync(caller.WorkspaceId, cancellationToken);
        if (policies is not { AdminsCanManageRoles: true })
            return Result.Failure(Error.Forbidden(DisabledCode, "Role management is switched off for this gym. Ask the platform administrator."));

        var holdsPermission = caller.PermissionNames.Contains(PermissionCatalog.Names.RolesManage, StringComparer.OrdinalIgnoreCase);
        if (holdsPermission || await WorkspaceAdminGuard.IsAdminAsync(caller, caller.WorkspaceId, workspaceMembershipRepository, cancellationToken))
            return Result.Success();

        return Result.Failure(Error.Forbidden(NotAllowedCode, "Only a gym admin can manage roles."));
    }
}
