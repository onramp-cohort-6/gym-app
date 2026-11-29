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
}
