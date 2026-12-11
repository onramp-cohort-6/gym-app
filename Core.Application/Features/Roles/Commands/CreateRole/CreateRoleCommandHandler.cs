using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Application.Features.Roles.Commands.CreateRole;

public sealed class CreateRoleCommandHandler(
    ICallerContextService callerContextService,
    IRoleManagementGuard roleManagementGuard,
    IPermissionRepository permissionRepository,
    IRoleRepository roleRepository,
    IActivityLogService activityLogService,
    ILogger<CreateRoleCommandHandler> logger) : IRequestHandler<CreateRoleCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreateRoleCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
        {
            logger.LogWarning("CreateRole rejected — no authenticated caller");
            return Result<Guid>.Failure(callerResult.Error);
        }
        var caller = callerResult.Value!;

        var guard = await roleManagementGuard.CheckAsync(caller, cancellationToken);
        if (!guard.IsSuccess)
            return Result<Guid>.Failure(guard.Error);

        // Level 0 was the SuperAdmin role — retired in batch A1 (platform powers now ride on
        // User.IsPlatformAdmin). Nobody may create another Level-0 role: it would mint
        // role_level=0 claims and reintroduce the exact ambiguity A1 removes.
        if (request.Level <= 0)
        {
            logger.LogWarning("CreateRole rejected — Level 0 is reserved (retired SuperAdmin tier)");
            return Result<Guid>.Failure(Error.Forbidden("Roles.LevelTooHigh", "Level 0 is reserved and cannot be assigned to a role."));
        }

        if (!caller.IsPlatformAdmin && request.Level <= caller.RoleLevel)
        {
            logger.LogWarning(
                "CreateRole rejected — CallerLevel={CallerLevel} cannot create role at Level={RequestedLevel}",
                caller.RoleLevel, request.Level);
            return Result<Guid>.Failure(Error.Forbidden("Roles.LevelTooHigh", "You cannot create a role with level equal or higher than your own."));
        }

        if (!caller.IsPlatformAdmin && request.WorkspaceId is not null && request.WorkspaceId != caller.WorkspaceId)
        {
            // A3 (Decision 4): a workspace caller may only create custom roles inside their
            // current workspace — the new role's WorkspaceId is forced to it below, never trusted
            // from the request. Global roles are platform-admin only.
            logger.LogWarning(
                "CreateRole rejected — WorkspaceId={TargetWorkspace} is not the caller's workspace WorkspaceId={CallerWorkspace}",
                request.WorkspaceId, caller.WorkspaceId);
            return Result<Guid>.Failure(Error.Forbidden("Roles.OutOfScope", "Custom roles can only be created in your current workspace."));
        }

        var requested = request.PermissionNames.Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        var notAllowed = requested
            .Where(p => !caller.PermissionNames.Contains(p, StringComparer.OrdinalIgnoreCase))
            .ToList();

        if (notAllowed.Count != 0)
        {
            logger.LogWarning(
                "CreateRole rejected — delegation violation for CallerUserId={UserId} disallowed permissions: {Permissions}",
                caller.UserId, string.Join(", ", notAllowed));
            return Result<Guid>.Failure(Error.Forbidden("Roles.PermissionDelegation", "You can only assign permissions you already have."));
        }

        var permissions = await permissionRepository.GetByNamesAsync(requested, cancellationToken);
        if (permissions.Count != requested.Count)
        {
            logger.LogWarning("CreateRole rejected — one or more requested permissions are unknown");
            return Result<Guid>.Failure(Error.Validation("Roles.UnknownPermission", "One or more permissions are invalid."));
        }

        var role = new Role
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Description = request.Description,
            Level = request.Level,
            WorkspaceId = caller.IsPlatformAdmin ? request.WorkspaceId : caller.WorkspaceId
        };

        roleRepository.Add(role);
        roleRepository.AddRolePermissions(permissions.Select(p => new RolePermission { RoleId = role.Id, PermissionId = p.Id }));
        await roleRepository.SaveChangesAsync(cancellationToken);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: role.WorkspaceId,
            entityType: "Role",
            entityId: role.Id,
            action: "Created",
            metadata: null,
            cancellationToken: cancellationToken);

        logger.LogInformation(
            "Role created — RoleId={RoleId} Name={Name} Level={Level} WorkspaceId={WorkspaceId} by CallerUserId={CallerId}",
            role.Id, role.Name, role.Level, role.WorkspaceId, caller.UserId);

        return Result<Guid>.Success(role.Id);
    }
}
