using Core.Application.Common.Interfaces;

namespace Core.Application.Common.Policy;

/// <summary>
/// The ONE rule for "this caller must verify their email now" (S9). Used by the sign-in gate
/// (<c>EmailVerificationEnforcementBehavior</c>) and by <c>GET /me/policy</c> so the UI hint
/// can never disagree with enforcement. Never gates a username-only user, a platform admin
/// (the override authority) or a support session.
/// </summary>
public static class EmailVerificationRule
{
    public static bool IsRequired(PolicySnapshot snapshot, CallerContext caller) =>
        snapshot.ForceEmailVerificationAtSignIn
        && caller.HasEmail
        && !caller.EmailVerified
        && !caller.IsPlatformAdmin
        && !caller.IsSupportSession;
}
