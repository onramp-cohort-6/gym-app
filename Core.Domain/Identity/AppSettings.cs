using Core.Domain.Common;

namespace Core.Domain.Identity;

/// <summary>
/// Single-row, app-wide configuration toggles, editable at runtime by SuperAdmin via
/// <c>GET/PUT /api/v1/settings</c> — no redeploy required. First slice of a larger planned
/// policy-engine (see Plan.md, Resolved Decisions Log, item 18) — starts global; expected to move onto <see cref="Workspace"/>
/// once different orgs on the same installation need different policies.
/// </summary>
public sealed class AppSettings : AuditableEntity
{
    /// <summary>
    /// Stable singleton row id — always look this row up by this id, never create a second one.
    /// </summary>
    public static readonly Guid SingletonId = Guid.Parse("00000000-0000-0000-0000-0000000000a0");

    /// <summary>
    /// When false, <c>EmailVerificationBehavior</c> skips its check entirely for every command
    /// tagged <c>IRequireVerifiedEmail</c> — an unverified email no longer blocks anything,
    /// app-wide.
    /// </summary>
    public bool RequireEmailVerification { get; set; }

    /// <summary>
    /// S9 sign-in gate switch. When true AND <c>RequireEmailVerification</c> is on AND email can be
    /// delivered, an unverified user is blocked from everything except the verification routes
    /// (<c>EmailVerificationEnforcementBehavior</c>). Default false so turning the email service on
    /// never locks existing unverified users out by itself; the owner flips it once the verify
    /// screen is live and existing users were verified or told.
    /// </summary>
    public bool ForceEmailVerificationAtSignIn { get; set; }

    /// <summary>
    /// When false, MFA stands down app-wide: login never issues a challenge regardless of any
    /// user's individually-enabled channels, and enabling a new channel is rejected outright.
    /// </summary>
    public bool MfaFeatureEnabled { get; set; }

    /// <summary>
    /// Access-token revocation cutoff written by the platform-admin revoke-all-sessions
    /// command. JWT validation rejects any access token whose issued-at second predates
    /// this value (see <c>AccessTokenCutoffRule</c>). Null means never used — no cutoff
    /// is enforced and behavior is unchanged.
    /// </summary>
    public DateTimeOffset? TokensValidAfter { get; set; }

    /// <summary>
    /// True once the platform admin finished the first-run setup wizard (platform switches, sign-up,
    /// verification, MFA, first organisation). Written only through <c>IInstallationSettingsWriter</c>.
    /// </summary>
    public bool SetupCompleted { get; set; }

    // ── Per-channel MFA switches (S7). All default ON so behaviour is unchanged: a channel is
    //    usable only when its delivery service is active AND its switch is on. Written only
    //    through IMfaChannelSettingsWriter, never by UpdateAppSettings. ─────────────────────
    public bool MfaTotpEnabled { get; set; } = true;
    public bool MfaEmailEnabled { get; set; } = true;
    public bool MfaSmsEnabled { get; set; } = true;
    public bool MfaWhatsAppEnabled { get; set; } = true;
    public bool MfaPushEnabled { get; set; } = true;

    /// <summary>
    /// Retire-before-off: the channel that is being switched off but stays usable until
    /// <see cref="MfaRetireDeadline"/>; after the deadline the policy treats it as off. One
    /// channel at a time. Null = nothing retiring.
    /// </summary>
    public MfaChannel? MfaRetiringChannel { get; set; }

    public DateTimeOffset? MfaRetireDeadline { get; set; }
}
