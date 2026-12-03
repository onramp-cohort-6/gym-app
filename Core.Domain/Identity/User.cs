using Core.Domain.Common;

namespace Core.Domain.Identity;

public sealed class User : AuditableEntity
{
    public string? Email { get; set; }
    public string PasswordHash { get; set; } = null!;

    public bool IsActive { get; set; } = true;
    public bool IsDeleted { get; set; }

    /// <summary>
    /// Platform operator flag — replaces the retired Level-0 "SuperAdmin" role (Phase 19
    /// finishing pass, batch A1). Platform powers live on the identity, not on any
    /// workspace membership, so they survive switching into a workspace where the user
    /// holds an ordinary role.
    /// </summary>
    public bool IsPlatformAdmin { get; set; }

    /// <summary>
    /// When true, every API call is rejected with <c>Auth.CredentialsChangeRequired</c> until the
    /// user rotates their credentials (password — enforced by the credentials-change pipeline
    /// behavior). Seeded on the well-known development admin so a deployment can't keep shipping
    /// the publicly known <c>admin@example.com</c>/<c>Admin@1234</c> pair.
    /// </summary>
    public bool MustChangeCredentials { get; set; }

    /// <summary>
    /// Second forced-change level, "password only": set when an admin creates or resets this
    /// user inside a Managed organisation, cleared when the user chooses a new password.
    /// Unlike <see cref="MustChangeCredentials"/> the email and username stay as they are.
    /// </summary>
    public bool MustChangePassword { get; set; }

    /// <summary>
    /// Support user (S6): never a platform admin, created and edited only by the platform admin,
    /// may start a support session only in the (organisation, role) pairs of its
    /// <see cref="AssistantGrant"/> rows.
    /// </summary>
    public bool IsAssistant { get; set; }

    /// <summary>
    /// When the password was last set (registration, change, reset, first credentials).
    /// Null = unknown (accounts that predate this column) — treated as NOT older than any
    /// organisation "required since" date until the user changes the password once.
    /// </summary>
    public DateTimeOffset? PasswordChangedAt { get; set; }

    /// <summary>
    /// The workspace this user was last switched into — a login default only, never used
    /// for authorization. Nullable with ON DELETE SET NULL so deleting a workspace never
    /// deletes or breaks the accounts pointing at it; a null simply falls back to the
    /// oldest active membership at the next login.
    /// </summary>
    public Guid? LastWorkspaceId { get; set; }

    /// <summary>Consecutive wrong-password attempts; reset by a correct one. At <see cref="MaxFailedLogins"/> the account locks.</summary>
    public int FailedLoginCount { get; set; }

    /// <summary>While in the future, password login is refused with the same generic 401 (no lock state leaks).</summary>
    public DateTimeOffset? LockedUntil { get; set; }

    public const int MaxFailedLogins = 10;
    public static readonly TimeSpan LockDuration = TimeSpan.FromMinutes(15);

    public bool IsLockedOut => LockedUntil.HasValue && LockedUntil.Value > DateTimeOffset.UtcNow;
    public Workspace? LastWorkspace { get; set; }

    public string? ProfilePicUrl { get; set; }

    private string? _username;

    /// <summary>
    /// Display form, as typed. Setting it is the only way <see cref="UsernameNormalized"/>
    /// changes — handlers never write the normalized column directly.
    /// </summary>
    public string? Username
    {
        get => _username;
        set
        {
            _username = value;
            UsernameNormalized = string.IsNullOrWhiteSpace(value) ? null : UsernameRules.Normalize(value);
        }
    }

    /// <summary>Lower-cased, trimmed copy of <see cref="Username"/>; the platform-unique key (partial unique index over non-deleted rows).</summary>
    public string? UsernameNormalized { get; private set; }

    public string? DateOfBirth { get; set; }

    public string? FirstName { get; set; }
    public string? LastName { get; set; }

    public bool EmailVerified { get; set; }

    /// <summary>
    /// False for an account created by an external sign-in (Phase 9) that never chose a password: its stored
    /// hash is random and unknowable, so password login cannot work. Set back to true by every path that lets
    /// the user choose a password (reset by email, admin reset). The "never lose your last sign-in method"
    /// guard on unlinking reads this.
    /// </summary>
    public bool HasLocalPassword { get; set; } = true;

    public Gender? Gender { get; set; }

    /// <summary>
    /// One-to-one with the <c>MfaSettings</c> table. Not defaulted to <c>new()</c> — like
    /// <see cref="Role"/>, it's only ever populated by EF via <c>.Include(u => u.Mfa)</c>.
    /// A repository method that returns a full <see cref="User"/> but forgets that Include
    /// will surface as an immediate <see cref="NullReferenceException"/> on first access,
    /// rather than silently masking real data with an empty default instance.
    /// </summary>
    public MfaSettings Mfa { get; set; } = null!;

    /// <summary>
    /// One-to-one with the <c>NotificationSettings</c> table. Same pattern as <see cref="Mfa"/> —
    /// only populated via <c>.Include(u => u.Notifications)</c>, never defaulted to <c>new()</c>.
    /// </summary>
    public NotificationSettings Notifications { get; set; } = null!;

    public List<Address> Addresses { get; set; } = [];
    public List<SocialLink> SocialLinks { get; set; } = [];
    public List<PhoneNumber> PhoneNumbers { get; set; } = [];

    /// <summary>
    /// The number every phone-based MFA channel (SMS, WhatsApp) delivers to: the oldest CONFIRMED number, or null when none is
    /// confirmed. Needs <see cref="PhoneNumbers"/> loaded. One rule for enabling, sending and the lock below.
    /// </summary>
    public PhoneNumber? GetMfaPhoneNumber() =>
        PhoneNumbers.Where(p => p.IsVerified).OrderBy(p => p.CreatedAt).ThenBy(p => p.Id).FirstOrDefault();

    /// <summary>True while SMS or WhatsApp MFA is on. Needs <see cref="Mfa"/> loaded.</summary>
    public bool HasPhoneMfaEnabled => Mfa is not null && (Mfa.IsSmsMfaEnabled || Mfa.IsWhatsAppMfaEnabled);
}
