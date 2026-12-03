using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Workspaces.Commands.SuspendWorkspace;

/// <summary>
/// Platform admin only. Suspends a workspace directly (<c>Workspace.IsSuspended</c>, a flag of its
/// own, separate from the user-deactivation cascade's <c>IsActive</c>): its members are refused
/// like members of an inactive workspace (401 <c>Auth.WorkspaceAccessRevoked</c> on their next
/// request; sign-in, refresh and switch land elsewhere or fail) while every row stays intact.
/// Refused for the caller's own session workspace (so the acting platform admin always keeps a
/// usable workspace and the last-platform-admin lock-out cannot happen). <paramref name="Reason"/> is an optional note (max 500).
/// </summary>
public sealed record SuspendWorkspaceCommand(Guid WorkspaceId, string? Reason = null) : ICommand;
