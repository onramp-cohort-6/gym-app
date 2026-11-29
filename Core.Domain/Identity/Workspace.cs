using Core.Domain.Common;

namespace Core.Domain.Identity;

public sealed class Workspace : AuditableEntity
{
    public string Name { get; set; } = null!;

    /// <summary>
    /// False when the workspace is suspended — blocks login/switch into it. Set automatically
    /// when a SuperAdmin deactivates a user who holds an Admin-level membership here (cascades
    /// regardless of whether other members remain), and reversed when that user is reactivated.
    /// Also settable directly by a SuperAdmin (workspace suspension, Plan.md Phase 20).
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Personal (public sign-up) or Managed (platform-admin created for a client).
    /// Init-only: fixed at creation, no code path may change it afterwards.
    /// </summary>
    public WorkspaceKind Kind { get; init; } = WorkspaceKind.Personal;

    /// <summary>
    /// Managed organisations only: members whose password was last set before this moment
    /// must choose a new one at their next request. Null = no requirement; clearing it frees
    /// everyone. Never enforced in a Personal organisation.
    /// </summary>
    public DateTimeOffset? PasswordChangeRequiredSince { get; set; }

    /// <summary>
    /// The platform admin delegated MFA reset to this organisation's admins (off by default):
    /// an Admin-level member may then reset the MFA of ordinary members of this organisation,
    /// never of another admin. Platform admin and support users can always reset.
    /// </summary>
    public bool MfaResetDelegated { get; set; }

    /// <summary>
    /// Managed organisations only: the exact (case-insensitive, no wildcard, no sub-domain) email
    /// domains this organisation accepts for NEW members; empty = no restriction recorded.
    /// Existing members whose domain does not match are flagged, never removed.
    /// </summary>
    public List<string> AllowedDomains { get; set; } = [];
}
