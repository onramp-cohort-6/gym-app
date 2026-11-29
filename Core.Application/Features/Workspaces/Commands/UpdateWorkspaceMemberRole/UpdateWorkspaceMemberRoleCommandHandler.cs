using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Workspaces.Commands.UpdateWorkspaceMemberRole;

public sealed class UpdateWorkspaceMemberRoleCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IRoleRepository roleRepository,
    IActivityLogService activityLogService,
    ILogger<UpdateWorkspaceMemberRoleCommandHandler> logger) : IRequestHandler<UpdateWorkspaceMemberRoleCommand, Result>
{
    public async Task<Result> Handle(UpdateWorkspaceMemberRoleCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (!await WorkspaceAdminGuard.IsAdminAsync(caller, request.WorkspaceId, workspaceMembershipRepository, cancellationToken))
        {
                return Result.Failure(Error.Forbidden("Workspace.NotAdmin", "You must be an admin of this workspace to change member roles."));
            }

        var newRole = await roleRepository.GetByIdAsync(request.RoleId, cancellationToken);
        if (newRole is null)
            return Result.Failure(Error.NotFound("Role.NotFound", "Role not found."));

        var members = await workspaceMembershipRepository.GetByWorkspaceIdAsync(request.WorkspaceId, cancellationToken);
        var target = members.FirstOrDefault(m => m.UserId == request.UserId);
        if (target is null)
            return Result.Failure(Error.NotFound("Workspace.MemberNotFound", "That person is not a member of this workspace."));

        var soleAdminViolation = WorkspaceSoleAdminRule.DemotionViolation(members, target, newRole.Level);
        if (soleAdminViolation is not null)
        {
            return Result.Failure(soleAdminViolation);
        }

        target.RoleId = newRole.Id;

        await workspaceMembershipRepository.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Workspace member role updated — WorkspaceId={WorkspaceId} UserId={UserId} RoleId={RoleId} By={By}",
            request.WorkspaceId, request.UserId, request.RoleId, caller.UserId);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: request.WorkspaceId,
            entityType: "WorkspaceMembership",
            entityId: target.Id,
            action: "RoleChanged",
            metadata: null,
            cancellationToken: cancellationToken);

        return Result.Success();
    }
}
