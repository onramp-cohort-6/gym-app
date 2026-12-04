using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Workspaces.Commands.DeleteWorkspace;

public sealed class DeleteWorkspaceCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceRepository workspaceRepository,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IFeatureSwitchRepository featureSwitchRepository,
    IActivityLogService activityLogService,
    ILogger<DeleteWorkspaceCommandHandler> logger) : IRequestHandler<DeleteWorkspaceCommand, Result>
{
    public async Task<Result> Handle(DeleteWorkspaceCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (!await WorkspaceAdminGuard.IsAdminAsync(caller, request.WorkspaceId, workspaceMembershipRepository, cancellationToken))
        {
                return Result.Failure(Error.Forbidden("Workspace.NotAdmin", "You must be an admin of this workspace to delete it."));
            }

        var workspace = await workspaceRepository.GetByIdAsync(request.WorkspaceId, cancellationToken);
        if (workspace is null)
            return Result.Failure(Error.NotFound("Workspace.NotFound", "Workspace not found."));

        // Tracked, with User included — lets us repoint each member's LastWorkspaceId
        // without a second fetch (see IWorkspaceMembershipRepository.GetByWorkspaceIdAsync).
        var members = await workspaceMembershipRepository.GetByWorkspaceIdAsync(request.WorkspaceId, cancellationToken);

        // Every user must always belong to at least one workspace (Plan.md Phase 19) — refuse
        // rather than silently leaving someone with zero, or guessing which workspace to drop
        // them into.
        // One query for every affected member's fallback workspace (not one query per member).
        var affected = members.Where(m => m.User.LastWorkspaceId == request.WorkspaceId).Select(m => m.UserId).Distinct().ToList();
        var fallbacks = await workspaceMembershipRepository.GetFallbackWorkspaceIdsAsync(affected, request.WorkspaceId, cancellationToken);
        foreach (var member in members)
        {
            if (member.User.LastWorkspaceId != request.WorkspaceId)
                continue;

            if (!fallbacks.TryGetValue(member.UserId, out var fallbackWorkspaceId))
            {
                return Result.Failure(Error.Conflict(
                    "Workspace.WouldOrphanMember",
                    $"Cannot delete this workspace — {member.User.Email} has no other workspace. Remove them or add them elsewhere first."));
            }

            member.User.LastWorkspaceId = fallbackWorkspaceId;
        }

        await featureSwitchRepository.RemoveForWorkspaceAsync(request.WorkspaceId, members.Select(m => m.Id).ToList(), cancellationToken);
        workspaceRepository.Remove(workspace); // WorkspaceMemberships cascade-delete in the DB.
        await workspaceRepository.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Workspace deleted — WorkspaceId={WorkspaceId} By={By}", request.WorkspaceId, caller.UserId);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: null,
            entityType: "Workspace",
            entityId: request.WorkspaceId,
            action: "Deleted",
            metadata: null,
            cancellationToken: cancellationToken);

        return Result.Success();
    }
}
