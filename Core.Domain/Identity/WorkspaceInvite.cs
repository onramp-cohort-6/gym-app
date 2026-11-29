using Core.Domain.Common;

namespace Core.Domain.Identity;

/// <summary>
/// A pending invitation to join a workspace, sent to an email address that has no account yet
/// (an <c>AddWorkspaceMemberCommand</c> for an existing account skips this entirely — see
/// <c>InviteWorkspaceMemberCommandHandler</c>). Accepting one (<c>AcceptWorkspaceInviteCommand</c>)
/// creates the account, marks the email verified (clicking the link proves it), and attaches the
/// invited membership — same reconciliation Plan.md Phase 20 describes.
/// </summary>
public sealed class WorkspaceInvite : AuditableEntity
{
    public Guid WorkspaceId { get; set; }
    public Workspace Workspace { get; set; } = null!;

    public string Email { get; set; } = null!;

    public Guid RoleId { get; set; }
    public Role Role { get; set; } = null!;

    public Guid InvitedByUserId { get; set; }

    public string TokenHash { get; set; } = null!;
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? AcceptedAt { get; set; }
}
