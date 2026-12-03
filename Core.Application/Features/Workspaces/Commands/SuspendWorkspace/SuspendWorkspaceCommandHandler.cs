using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Workspaces.Commands.SuspendWorkspace;

public sealed class SuspendWorkspaceCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceRepository workspaceRepository,
    IActivityLogService activityLogService,
    ILogger<SuspendWorkspaceCommandHandler> logger) : IRequestHandler<SuspendWorkspaceCommand, Result>
{
    public async Task<Result> Handle(SuspendWorkspaceCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (!caller.IsPlatformAdmin)
        {
            return Result.Failure(Error.Forbidden(
                "Workspace.SuspendNotAllowed", "Only a platform admin can suspend a workspace."));
        }

        var workspace = await workspaceRepository.GetByIdAsync(request.WorkspaceId, cancellationToken);
        if (workspace is null)
            return Result.Failure(Error.NotFound("Workspace.NotFound", "Workspace not found."));

        if (workspace.IsSuspended)
            return Result.Failure(Error.Conflict("Workspace.AlreadySuspended", "This workspace is already suspended."));

        // Suspending the workspace the caller is working in would cut off their own session.
        if (caller.WorkspaceId == request.WorkspaceId)
        {
            return Result.Failure(Error.Conflict(
                "Workspace.CannotSuspendOwn", "You cannot suspend the workspace you are currently working in. Switch to another workspace first."));
        }

        var reason = string.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim();
        workspace.IsSuspended = true;
        workspace.SuspendedAt = DateTimeOffset.UtcNow;
        workspace.SuspendedBy = caller.UserId;
        workspace.SuspensionReason = reason;
        await workspaceRepository.SaveChangesAsync(cancellationToken);

        logger.LogWarning(
            "Workspace suspended — WorkspaceId={WorkspaceId} By={By}", request.WorkspaceId, caller.UserId);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: request.WorkspaceId,
            entityType: "Workspace",
            entityId: request.WorkspaceId,
            action: "WorkspaceSuspended",
            metadata: reason is null ? null : System.Text.Json.JsonSerializer.Serialize(new { reason }),
            cancellationToken: cancellationToken);

        return Result.Success();
    }
}
