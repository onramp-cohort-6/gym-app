using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Workspaces.Commands.RevokeWorkspaceInvite;

/// <summary>
/// Cancels an open invitation: the row is deleted, so its link answers "invalid or expired" from then on (the
/// activity log keeps the record that it existed). An accepted invite cannot be revoked. Deliberately not behind the
/// <c>inviteByEmail</c> feature: switching invites off must never stop an admin from killing an outstanding link.
/// Platform admin or Admin-level member (<c>WorkspaceAdminGuard</c>).
/// </summary>
public sealed record RevokeWorkspaceInviteCommand(Guid WorkspaceId, Guid InviteId) : ICommand;
