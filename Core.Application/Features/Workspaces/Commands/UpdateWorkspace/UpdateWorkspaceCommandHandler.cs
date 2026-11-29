using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Workspaces.Commands.UpdateWorkspace;

public sealed class UpdateWorkspaceCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceRepository workspaceRepository,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IActivityLogService activityLogService,
    ILogger<UpdateWorkspaceCommandHandler> logger) : IRequestHandler<UpdateWorkspaceCommand, Result>
{
    public async Task<Result> Handle(UpdateWorkspaceCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (!await WorkspaceAdminGuard.IsAdminAsync(caller, request.WorkspaceId, workspaceMembershipRepository, cancellationToken))
        {
                return Result.Failure(Error.Forbidden("Workspace.NotAdmin", "You must be an admin of this workspace to rename it."));
            }

        var workspace = await workspaceRepository.GetByIdAsync(request.WorkspaceId, cancellationToken);
        if (workspace is null)
            return Result.Failure(Error.NotFound("Workspace.NotFound", "Workspace not found."));

        workspace.Name = request.Name;
        await workspaceRepository.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Workspace renamed — WorkspaceId={WorkspaceId} By={By}", request.WorkspaceId, caller.UserId);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: request.WorkspaceId,
            entityType: "Workspace",
            entityId: request.WorkspaceId,
            action: "Renamed",
            metadata: null,
            cancellationToken: cancellationToken);

        return Result.Success();
    }
}
