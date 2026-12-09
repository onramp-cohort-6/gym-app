using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Application.Features.Roles.Commands.AssignRolePermissions;

public sealed class AssignRolePermissionsCommandHandler(
    ICallerContextService callerContextService,
    IRoleManagementGuard roleManagementGuard,
    IPermissionRepository permissionRepository,
    IRoleRepository roleRepository,
    IActivityLogService activityLogService,
    ILogger<AssignRolePermissionsCommandHandler> logger) : IRequestHandler<AssignRolePermissionsCommand, Result>
{
    public async Task<Result> Handle(AssignRolePermissionsCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var guard = await roleManagementGuard.CheckAsync(caller, cancellationToken);
        if (!guard.IsSuccess)
            return Result.Failure(guard.Error);

        var role = await roleRepository.GetByIdAsync(request.RoleId, cancellationToken);
        if (role is null)
        {
            return Result.Failure(Error.NotFound("Roles.NotFound", "Role not found."));
        }

        if (!caller.IsPlatformAdmin)
        {
            if (role.Level <= caller.RoleLevel)
            {
                logger.LogWarning(
                    "AssignRolePermissions rejected — CallerLevel={CallerLevel} cannot modify RoleId={RoleId} at Level={RoleLevel}",
                    caller.RoleLevel, request.RoleId, role.Level);
                return Result.Failure(Error.Forbidden("Roles.RoleLevelNotAllowed", "You cannot modify permissions for a role equal or higher than your own."));
            }

            // A3 (Decision 4): only custom roles of the caller's current workspace —
            // global roles and other workspaces' roles are platform-admin only.
            if (role.WorkspaceId != caller.WorkspaceId)
            {
                logger.LogWarning(
                    "AssignRolePermissions rejected — CallerWorkspace={CallerWorkspace} cannot modify RoleId={RoleId} in Workspace={RoleWorkspace}",
                    caller.WorkspaceId, request.RoleId, role.WorkspaceId);
                return Result.Failure(Error.Forbidden("Roles.OutOfScope", "Role is outside your workspace scope."));
            }
        }

        var requested = (request.PermissionNames ?? [])
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (!caller.IsPlatformAdmin)
        {
            var notAllowed = requested
                .Where(p => !caller.PermissionNames.Contains(p))
                .ToList();

            if (notAllowed.Count != 0)
            {
                logger.LogWarning(
                    "AssignRolePermissions rejected — delegation violation for CallerUserId={CallerId} disallowed: {Permissions}",
                    caller.UserId, string.Join(", ", notAllowed));
                return Result.Failure(Error.Forbidden("Roles.PermissionDelegation", "You can only assign permissions you already have."));
            }
        }

        var permissions = await permissionRepository.GetByNamesAsync(requested, cancellationToken);
        if (permissions.Count != requested.Count)
        {
            logger.LogWarning("AssignRolePermissions rejected — one or more requested permissions are unknown");
            return Result.Failure(Error.Validation("Roles.UnknownPermission", "One or more permissions are invalid."));
        }

        roleRepository.RemoveRolePermissions(role.Id);
        roleRepository.AddRolePermissions(permissions.Select(p => new RolePermission { RoleId = role.Id, PermissionId = p.Id }));
        await roleRepository.SaveChangesAsync(cancellationToken);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: role.WorkspaceId,
            entityType: "Role",
            entityId: role.Id,
            action: "PermissionsUpdated",
            metadata: null,
            cancellationToken: cancellationToken);

        logger.LogInformation(
            "Role permissions updated — RoleId={RoleId} Permissions=[{Permissions}] by CallerUserId={CallerId}",
            request.RoleId, string.Join(", ", requested), caller.UserId);

        return Result.Success();
    }
}
