using Core.Application.Common.Cqrs;
using Core.Application.Features.Workspaces.Queries.GetWorkspaceSettings;

namespace Core.Application.Features.Workspaces.Commands.UpdateWorkspaceSettings;

/// <summary>
/// Replaces the branding values of the caller's session workspace (<c>PUT /workspaces/mine/settings</c>):
/// a blank or missing value clears that setting. The logo has its own upload and delete endpoints.
/// Platform admin or an Admin-level member of the workspace.
/// </summary>
public sealed record UpdateWorkspaceSettingsCommand(
    string? DisplayName,
    string? TimeZone,
    string? Currency) : ICommand<WorkspaceSettingsResponse>;
