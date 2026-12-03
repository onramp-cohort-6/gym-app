using MediatR;
using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Workspaces.Commands.DeleteWorkspaceLogo;

public sealed class DeleteWorkspaceLogoCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceRepository workspaceRepository,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IFileStorageService fileStorageService,
    IActivityLogService activityLogService) : IRequestHandler<DeleteWorkspaceLogoCommand, Result>
{
    public async Task<Result> Handle(DeleteWorkspaceLogoCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (!await WorkspaceAdminGuard.IsAdminAsync(caller, caller.WorkspaceId, workspaceMembershipRepository, cancellationToken))
            return Result.Failure(Error.Forbidden(
                "Workspace.NotAdmin", "You must be an admin of this workspace to change its logo."));

        var workspace = await workspaceRepository.GetByIdAsync(caller.WorkspaceId, cancellationToken);
        if (workspace is null)
            return Result.Failure(Error.NotFound("Workspace.NotFound", "Workspace not found."));

        if (workspace.LogoUrl is null)
            return Result.Success();

        var previousUrl = workspace.LogoUrl;
        workspace.LogoUrl = null;
        await workspaceRepository.SaveChangesAsync(cancellationToken);
        await fileStorageService.DeleteAsync(previousUrl, cancellationToken);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: workspace.Id,
            entityType: "Workspace",
            entityId: workspace.Id,
            action: "LogoRemoved",
            metadata: null,
            cancellationToken: cancellationToken);

        return Result.Success();
    }
}
