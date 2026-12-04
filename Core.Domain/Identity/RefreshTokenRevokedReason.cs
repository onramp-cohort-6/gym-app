namespace Core.Domain.Identity;

/// <summary>
/// Why a refresh-token row was revoked (Plan.md decision #5). Only <see cref="RotatedOut"/> means "this token was
/// replaced by a newer one", so only a replay of a rotated-out token is the stolen-token signal that trips the
/// breach cascade; every other reason is a deliberate or administrative revoke, and presenting such a token is an
/// ordinary 401.
/// </summary>
public enum RefreshTokenRevokedReason
{
    /// <summary>Replaced by a newer token on refresh (or on a workspace switch). A replay outside the grace window is a breach signal.</summary>
    RotatedOut = 1,

    /// <summary>The user or an administrator ended the session on purpose: logout, revoke a session, sign out other devices, password reset, MFA reset or disable, revoke-all-sessions.</summary>
    UserRevoked = 2,

    /// <summary>Revoked by the breach cascade itself (every session of the user after a rotated-out token was replayed).</summary>
    BreachCascade = 3,

    /// <summary>Revoked because the account was deactivated or deleted.</summary>
    Deactivated = 4
}
