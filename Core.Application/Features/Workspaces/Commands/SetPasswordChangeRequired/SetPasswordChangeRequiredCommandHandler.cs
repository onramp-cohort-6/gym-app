using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Application.Features.Workspaces.Commands.SetPasswordChangeRequired;

public sealed class SetPasswordChangeRequiredCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceRepository workspaceRepository,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IActivityLogService activityLogService,
    ILogger<SetPasswordChangeRequiredCommandHandler> logger) : IRequestHandler<SetPasswordChangeRequiredCommand, Result>
{
    public async Task<Result> Handle(SetPasswordChangeRequiredCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (!await WorkspaceAdminGuard.IsAdminAsync(caller, request.WorkspaceId, workspaceMembershipRepository, cancellationToken))
        {
                return Result.Failure(Error.Forbidden(
                    "Workspace.NotAdmin", "You must be an admin of this workspace to require a password change."));
            }

        var workspace = await workspaceRepository.GetByIdAsync(request.WorkspaceId, cancellationToken);
        if (workspace is null)
            return Result.Failure(Error.NotFound("Workspace.NotFound", "Workspace not found."));

        // Personal organisations are never forced: the owner is the only member.
        if (workspace.Kind != WorkspaceKind.Managed)
        {
            return Result.Failure(Error.Conflict(
                "Workspace.NotManaged", "A password change can only be required in a Managed organisation."));
        }

        workspace.PasswordChangeRequiredSince = request.Required ? DateTimeOffset.UtcNow : null;
        await workspaceRepository.SaveChangesAsync(cancellationToken);

        logger.LogWarning(
            "Workspace password change requirement {State} — WorkspaceId={WorkspaceId} By={By}",
            request.Required ? "set" : "cleared", request.WorkspaceId, caller.UserId);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: request.WorkspaceId,
            entityType: "Workspace",
            entityId: request.WorkspaceId,
            action: request.Required ? "PasswordChangeRequired" : "PasswordChangeRequirementCleared",
            metadata: null,
            cancellationToken: cancellationToken);

        return Result.Success();
    }
}
