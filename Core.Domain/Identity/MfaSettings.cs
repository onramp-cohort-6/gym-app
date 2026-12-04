namespace Core.Domain.Identity;

/// <summary>
/// Every MFA-related field for a <see cref="User"/>, in its own <c>MfaSettings</c> table
/// (one row per user, <see cref="UserId"/> is both the primary key and the FK to
/// <c>Users.Id</c>). Accessed in code as <c>user.Mfa.*</c>. Always loaded via
/// <c>.Include(u => u.Mfa)</c> alongside the user — see <c>UserRepository</c> — since MFA
/// state is read on essentially every login/MFA-check code path.
/// </summary>
public sealed class MfaSettings
{
    /// <summary>Primary key and FK to <see cref="User.Id"/> — shared-key one-to-one.</summary>
    public Guid UserId { get; set; }

    public bool IsTotpMfaEnabled { get; set; }
    public string? TotpSecretEncrypted { get; set; }
    public DateTimeOffset? TotpEnabledAt { get; set; }

    public MfaChannel PreferredMfaChannel { get; set; } = MfaChannel.Totp;
    public bool IsEmailMfaEnabled { get; set; }
    public bool IsSmsMfaEnabled { get; set; }
    public bool IsWhatsAppMfaEnabled { get; set; }
    public bool IsPushMfaEnabled { get; set; }
    public string? DevicePushToken { get; set; }

    /// <summary>True when at least one second-factor channel is switched on.</summary>
    public bool HasAnyMethodEnabled =>
        IsTotpMfaEnabled || IsEmailMfaEnabled || IsSmsMfaEnabled || IsWhatsAppMfaEnabled || IsPushMfaEnabled;

    /// <summary>Switches every channel off and forgets the TOTP secret (the shared "reset MFA" outcome: platform-admin reset and
    /// the delayed self-service reset). Recovery codes and sessions are separate rows and are cleared by the caller.</summary>
    public void ClearAllMethods()
    {
        IsTotpMfaEnabled = false;
        TotpSecretEncrypted = null;
        TotpEnabledAt = null;
        IsEmailMfaEnabled = false;
        IsSmsMfaEnabled = false;
        IsWhatsAppMfaEnabled = false;
        IsPushMfaEnabled = false;
    }
}
