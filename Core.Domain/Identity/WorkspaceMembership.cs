using Core.Domain.Common;

namespace Core.Domain.Identity;

/// <summary>
/// One row per person *per workspace* — Phase 19's Identity/Membership split (see Plan.md).
/// Role becomes a property of the membership, not of the user: the same identity can hold a
/// different <see cref="RoleId"/> in every workspace it belongs to.
///
/// The only source of a user's role: the same identity can hold a different
/// <see cref="RoleId"/> in every workspace it belongs to, and every workspace-scoped
/// query resolves through this table.
/// </summary>
public sealed class WorkspaceMembership : AuditableEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public Guid WorkspaceId { get; set; }
    public Workspace Workspace { get; set; } = null!;

    public Guid RoleId { get; set; }
    public Role Role { get; set; } = null!;

    public bool IsActive { get; set; } = true;
    public DateTimeOffset JoinedAt { get; set; }
    public Guid? InvitedByUserId { get; set; }

    /// <summary>When the member left the gym (UTC). Set together with <see cref="IsActive"/> = false.</summary>
    public DateTimeOffset? LeftAt { get; set; }

    /// <summary>The leaving member asked for their content to be hidden.</summary>
    public bool HideRequestedByMember { get; set; }

    /// <summary>The gym asked for the leaving member's content to be hidden.</summary>
    public bool HideRequestedByGym { get; set; }

    /// <summary>Set when either side said yes: the member's content is hidden from this time.</summary>
    public DateTimeOffset? ContentHiddenAt { get; set; }
}
