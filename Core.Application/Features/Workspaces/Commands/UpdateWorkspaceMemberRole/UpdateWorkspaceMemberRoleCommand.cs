using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Workspaces.Commands.UpdateWorkspaceMemberRole;

/// <summary>Change a member's role within a workspace — "as workspace admin, modify ... users".
/// SuperAdmin or an Admin-level active member. Refused if it would leave the workspace with zero
/// active Admin-level members.</summary>
public sealed record UpdateWorkspaceMemberRoleCommand(Guid WorkspaceId, Guid UserId, Guid RoleId) : ICommand;
