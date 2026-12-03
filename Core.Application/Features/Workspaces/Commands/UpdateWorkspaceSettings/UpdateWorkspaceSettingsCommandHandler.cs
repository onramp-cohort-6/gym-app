using System.Text.Json;
using MediatR;
using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Workspaces.Queries.GetWorkspaceSettings;

namespace Core.Application.Features.Workspaces.Commands.UpdateWorkspaceSettings;

public sealed class UpdateWorkspaceSettingsCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceRepository workspaceRepository,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IActivityLogService activityLogService) : IRequestHandler<UpdateWorkspaceSettingsCommand, Result<WorkspaceSettingsResponse>>
{
    public async Task<Result<WorkspaceSettingsResponse>> Handle(UpdateWorkspaceSettingsCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<WorkspaceSettingsResponse>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (!await WorkspaceAdminGuard.IsAdminAsync(caller, caller.WorkspaceId, workspaceMembershipRepository, cancellationToken))
            return Result<WorkspaceSettingsResponse>.Failure(Error.Forbidden(
                "Workspace.NotAdmin", "You must be an admin of this workspace to change its settings."));

        var workspace = await workspaceRepository.GetByIdAsync(caller.WorkspaceId, cancellationToken);
        if (workspace is null)
            return Result<WorkspaceSettingsResponse>.Failure(Error.NotFound("Workspace.NotFound", "Workspace not found."));

        var displayName = WorkspaceSettingsRules.NormalizeText(request.DisplayName);
        var timeZone = WorkspaceSettingsRules.NormalizeText(request.TimeZone);
        var currency = WorkspaceSettingsRules.NormalizeCurrency(request.Currency);

        var changed = new List<string>();
        if (workspace.DisplayName != displayName) changed.Add("displayName");
        if (workspace.TimeZone != timeZone) changed.Add("timeZone");
        if (workspace.Currency != currency) changed.Add("currency");

        workspace.DisplayName = displayName;
        workspace.TimeZone = timeZone;
        workspace.Currency = currency;
        await workspaceRepository.SaveChangesAsync(cancellationToken);

        if (changed.Count > 0)
        {
            await activityLogService.LogAsync(
                userId: caller.UserId,
                workspaceId: workspace.Id,
                entityType: "Workspace",
                entityId: workspace.Id,
                action: "SettingsChanged",
                metadata: JsonSerializer.Serialize(new { changed, displayName, timeZone, currency }),
                cancellationToken: cancellationToken);
        }

        return Result<WorkspaceSettingsResponse>.Success(new WorkspaceSettingsResponse(
            workspace.Id, workspace.Name, workspace.DisplayName, workspace.LogoUrl, workspace.TimeZone, workspace.Currency));
    }
}
