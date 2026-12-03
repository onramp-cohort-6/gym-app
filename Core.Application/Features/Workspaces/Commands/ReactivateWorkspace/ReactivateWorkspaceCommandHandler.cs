using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Workspaces.Commands.ReactivateWorkspace;

public sealed class ReactivateWorkspaceCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceRepository workspaceRepository,
    IActivityLogService activityLogService,
    ILogger<ReactivateWorkspaceCommandHandler> logger) : IRequestHandler<ReactivateWorkspaceCommand, Result>
{
    public async Task<Result> Handle(ReactivateWorkspaceCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (!caller.IsPlatformAdmin)
        {
            return Result.Failure(Error.Forbidden(
                "Workspace.SuspendNotAllowed", "Only a platform admin can reactivate a workspace."));
        }

        var workspace = await workspaceRepository.GetByIdAsync(request.WorkspaceId, cancellationToken);
        if (workspace is null)
            return Result.Failure(Error.NotFound("Workspace.NotFound", "Workspace not found."));

        if (!workspace.IsSuspended)
            return Result.Failure(Error.Conflict("Workspace.NotSuspended", "This workspace is not suspended."));

        workspace.IsSuspended = false;
        workspace.SuspendedAt = null;
        workspace.SuspendedBy = null;
        workspace.SuspensionReason = null;
        await workspaceRepository.SaveChangesAsync(cancellationToken);

        logger.LogWarning(
            "Workspace reactivated — WorkspaceId={WorkspaceId} By={By}", request.WorkspaceId, caller.UserId);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: request.WorkspaceId,
            entityType: "Workspace",
            entityId: request.WorkspaceId,
            action: "WorkspaceReactivated",
            metadata: null,
            cancellationToken: cancellationToken);

        return Result.Success();
    }
}
