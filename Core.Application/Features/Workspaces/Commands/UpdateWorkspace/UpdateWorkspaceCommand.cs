using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Workspaces.Commands.UpdateWorkspace;

/// <summary>Rename a workspace — "as workspace admin, modify workspace name". SuperAdmin or an
/// Admin-level active member of the workspace.</summary>
public sealed record UpdateWorkspaceCommand(Guid WorkspaceId, string Name) : ICommand;
