using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Workspaces.Commands.DeleteWorkspace;

/// <summary>Permanently delete a workspace — "as workspace admin, delete the workspace".
/// SuperAdmin or an Admin-level active member. Refuses if any member would be left with zero
/// remaining workspaces (every user must always belong to at least one) — remove or reassign
/// them first.</summary>
public sealed record DeleteWorkspaceCommand(Guid WorkspaceId) : ICommand;
