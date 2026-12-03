using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Workspaces.Commands.ReactivateWorkspace;

/// <summary>
/// Platform admin only. Lifts a direct suspension (<c>Workspace.IsSuspended</c>): members get
/// their access back on the very next request. Never touches <c>IsActive</c>, so a workspace
/// that is also deactivated by the user-deactivation cascade stays inaccessible until that
/// user is reactivated.
/// </summary>
public sealed record ReactivateWorkspaceCommand(Guid WorkspaceId) : ICommand;
