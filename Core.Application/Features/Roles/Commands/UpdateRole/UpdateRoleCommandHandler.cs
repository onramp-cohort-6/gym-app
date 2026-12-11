using MediatR;
using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Roles.Commands.UpdateRole;

public sealed class UpdateRoleCommandHandler(
    ICallerContextService callerContextService,
    IRoleManagementGuard roleManagementGuard,
    IRoleRepository roleRepository) : IRequestHandler<UpdateRoleCommand, Result>
{
    public async Task<Result> Handle(UpdateRoleCommand request, CancellationToken cancellationToken)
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

        // Level 0 was the SuperAdmin role — retired in batch A1. Nobody may set another
        // role to Level 0 (it would mint role_level=0 claims again).
        if (request.Level <= 0)
            return Result.Failure(Error.Forbidden("Roles.RoleLevelNotAllowed", "Level 0 is reserved and cannot be assigned to a role."));

        // Level rule: cannot set role level equal/higher than yours; and cannot modify roles equal/higher than yours.
        if (!caller.IsPlatformAdmin)
        {
            if (role.Level <= caller.RoleLevel)
            {
                return Result.Failure(Error.Forbidden("Roles.RoleLevelNotAllowed", "You cannot modify a role equal or higher than your own."));
            }

            if (request.Level <= caller.RoleLevel)
            {
                return Result.Failure(Error.Forbidden("Roles.RoleLevelNotAllowed", "You cannot set a role level equal or higher than your own."));
            }

            if (request.WorkspaceId is null)
            {
                return Result.Failure(Error.Forbidden("Roles.WorkspaceRequired", "WorkspaceId is required for workspace-scoped role update."));
            }

            // A3 (Decision 4): only custom roles of the caller's current workspace may be
            // touched — global roles (WorkspaceId null) and other workspaces' roles are
            // platform-admin only.
            if (role.WorkspaceId != caller.WorkspaceId || request.WorkspaceId != caller.WorkspaceId)
            {
                return Result.Failure(Error.Forbidden("Roles.OutOfScope", "Role is outside your workspace scope."));
            }
        }

        // A role's workspace is fixed at creation — a global role can't become
        // workspace-scoped (it would hijack memberships in that workspace) and a
        // workspace role can't be rehomed or globalized.
        if (request.WorkspaceId != role.WorkspaceId)
        {
            return Result.Failure(Error.Validation(
                "Roles.WorkspaceImmutable",
                "A role's workspace can't be changed."));
        }

        role.Name = request.Name;
        role.Description = request.Description;
        role.Level = request.Level;

        await roleRepository.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
