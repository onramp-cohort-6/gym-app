using Core.Domain.Common;

namespace Core.Domain.Identity;

/// <summary>
/// Where a membership stands in its gym (ER v4.2). <see cref="WorkspaceMembership.IsActive"/> stays the starter's
/// access flag and is true only when the status is <see cref="Active"/>.
/// </summary>
public enum MembershipStatus
{
    /// <summary>Joined with a code in a gym that requires approval; waiting for staff.</summary>
    Pending = 1,

    /// <summary>A full member of the gym.</summary>
    Active = 2,

    /// <summary>Staff rejected the join request. The user may ask again.</summary>
    Rejected = 3,

    /// <summary>The member left the gym (or the membership was ended).</summary>
    Left = 4,

    /// <summary>The person withdrew their own waiting request. The row stays as history; they may ask again.</summary>
    Cancelled = 5,
}

/// <summary>How a join was made. Only directory requests count toward the request limits.</summary>
public enum JoinSource
{
    /// <summary>A join code. Also every row made another way (invite, staff add) or before the column existed.</summary>
    Code = 0,

    /// <summary>A request from the public gym directory.</summary>
    Directory = 1,
}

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

    /// <summary>The gym's truth about this membership (ER v4.2). Kept in step with <see cref="IsActive"/>.</summary>
    public MembershipStatus Status { get; set; } = MembershipStatus.Active;

    /// <summary>Staff who approved or rejected the join request. No foreign key (history stays).</summary>
    public Guid? ApprovedByUserId { get; set; }

    /// <summary>When the join request was approved or rejected (UTC).</summary>
    public DateTimeOffset? ApprovedAt { get; set; }

    public JoinSource JoinSource { get; set; } = JoinSource.Code;

    public bool IsActive { get; set; } = true;
    public DateTimeOffset JoinedAt { get; set; }
    public Guid? InvitedByUserId { get; set; }

    /// <summary>The member whose personal invite code was used to join. No foreign key.</summary>
    public Guid? ReferredByUserId { get; set; }

    /// <summary>When the member left the gym (UTC). Set together with <see cref="IsActive"/> = false.</summary>
    public DateTimeOffset? LeftAt { get; set; }

    /// <summary>The leaving member asked for their content to be hidden.</summary>
    public bool HideRequestedByMember { get; set; }

    /// <summary>The gym asked for the leaving member's content to be hidden.</summary>
    public bool HideRequestedByGym { get; set; }

    /// <summary>Set when either side said yes: the member's content is hidden from this time.</summary>
    public DateTimeOffset? ContentHiddenAt { get; set; }
}
