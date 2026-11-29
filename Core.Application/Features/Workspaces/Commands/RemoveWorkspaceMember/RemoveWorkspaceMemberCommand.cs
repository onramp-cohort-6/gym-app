using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Workspaces.Commands.RemoveWorkspaceMember;

/// <summary>Remove a member from a workspace — "as workspace admin, modify ... users".
/// SuperAdmin or an Admin-level active member. Refused if the target has no other workspace
/// (every user needs at least one) or would leave the workspace with zero Admins.</summary>
public sealed record RemoveWorkspaceMemberCommand(Guid WorkspaceId, Guid UserId) : ICommand;
