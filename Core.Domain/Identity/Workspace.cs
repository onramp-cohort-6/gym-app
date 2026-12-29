using Core.Domain.Common;

namespace Core.Domain.Identity;

public sealed class Workspace : AuditableEntity
{
    public string Name { get; set; } = null!;

    /// <summary>
    /// False when the workspace is suspended — blocks login/switch into it. Set automatically
    /// when a SuperAdmin deactivates a user who holds an Admin-level membership here (cascades
    /// regardless of whether other members remain), and reversed when that user is reactivated.
    /// Not touched by direct suspension: see <see cref="IsSuspended"/>.
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// True when a platform admin suspended this workspace directly (Plan.md Phase 17). A flag of
    /// its own, deliberately separate from <see cref="IsActive"/>: the user-deactivation cascade
    /// flips only <see cref="IsActive"/>, so reactivating a user never lifts a suspension, and
    /// suspending never touches any user row. For access purposes a suspended workspace behaves
    /// like an inactive one (<see cref="IsUsable"/>). Data stays intact; reactivation restores
    /// access on the very next request.
    /// </summary>
    public bool IsSuspended { get; set; }

    /// <summary>When the direct suspension was applied (UTC); null while not suspended.</summary>
    public DateTimeOffset? SuspendedAt { get; set; }

    /// <summary>The platform admin who suspended it; null while not suspended.</summary>
    public Guid? SuspendedBy { get; set; }

    /// <summary>Optional note recorded with the suspension; null while not suspended.</summary>
    public string? SuspensionReason { get; set; }

    /// <summary>
    /// The one in-memory access rule: members may use the workspace only while it is neither
    /// deactivated (cascade) nor suspended (direct). Not mapped; queries spell out both flags.
    /// </summary>
    public bool IsUsable => IsActive && !IsSuspended;

    /// <summary>
    /// Personal (public sign-up) or Managed (platform-admin created for a client).
    /// Init-only: fixed at creation, no code path may change it afterwards.
    /// </summary>
    public WorkspaceKind Kind { get; init; } = WorkspaceKind.Personal;

    /// <summary>Only a Managed workspace acts as a gym; a Personal one is just a sign-up's own space.</summary>
    public bool IsGym => IsGymKind(Kind);

    /// <summary>The one answer to "is this a gym", for code that holds only the kind (a query projection).</summary>
    public static bool IsGymKind(WorkspaceKind kind) => kind == WorkspaceKind.Managed;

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

    /// <summary>
    /// Branding (Plan.md Phase 11): the name shown to members instead of <see cref="Name"/>
    /// (which stays the unique-ish identity label). Null = not set, show <see cref="Name"/>.
    /// </summary>
    public string? DisplayName { get; set; }

    /// <summary>
    /// Branding: URL of the logo stored through <c>IFileStorageService</c> (re-encoded to WebP).
    /// Null = no logo.
    /// </summary>
    public string? LogoUrl { get; set; }

    /// <summary>
    /// Workspace default time zone as an IANA id (for example <c>Asia/Beirut</c>); null = not set.
    /// Timestamps stay UTC everywhere: this only tells a client how to display them.
    /// </summary>
    public string? TimeZone { get; set; }

    /// <summary>Workspace default currency as an ISO 4217 code (for example <c>USD</c>); null = not set.</summary>
    public string? Currency { get; set; }
}
