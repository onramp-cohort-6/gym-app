using MediatR;
using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Workspaces.Queries.GetWorkspaceSettings;

public sealed class GetWorkspaceSettingsQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceRepository workspaceRepository,
    IWorkspaceMembershipRepository workspaceMembershipRepository) : IRequestHandler<GetWorkspaceSettingsQuery, Result<WorkspaceSettingsResponse>>
{
    public async Task<Result<WorkspaceSettingsResponse>> Handle(GetWorkspaceSettingsQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<WorkspaceSettingsResponse>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (!await WorkspaceAdminGuard.IsAdminAsync(caller, caller.WorkspaceId, workspaceMembershipRepository, cancellationToken))
            return Result<WorkspaceSettingsResponse>.Failure(Error.Forbidden(
                "Workspace.NotAdmin", "You must be an admin of this workspace to see its settings."));

        var workspace = await workspaceRepository.GetByIdAsync(caller.WorkspaceId, cancellationToken);
        if (workspace is null)
            return Result<WorkspaceSettingsResponse>.Failure(Error.NotFound("Workspace.NotFound", "Workspace not found."));

        return Result<WorkspaceSettingsResponse>.Success(new WorkspaceSettingsResponse(
            workspace.Id, workspace.Name, workspace.DisplayName, workspace.LogoUrl, workspace.TimeZone, workspace.Currency));
    }
}
