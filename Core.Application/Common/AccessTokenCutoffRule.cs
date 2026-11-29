namespace Core.Application.Common;

/// <summary>
/// The same-second rule behind <see cref="Interfaces.IAccessTokenCutoff"/>: JWT
/// <c>iat</c> has only whole-second precision while <c>AppSettings.TokensValidAfter</c>
/// is stored with sub-second precision, so the comparison truncates both to seconds.
///
/// A token is revoked iff its issued-at second is strictly before the cutoff's second —
/// tokens minted anywhere inside the same whole second as the cutoff remain valid. This
/// is what lets the revoke-all-sessions command store the cutoff first and still issue
/// the caller's fresh pair afterwards: the fresh token's iat can never be earlier than
/// the cutoff's second, even when both land in the same second.
/// </summary>
public static class AccessTokenCutoffRule
{
    public static bool IsRevoked(DateTimeOffset issuedAtUtc, DateTimeOffset? validAfterUtc)
    {
        if (validAfterUtc is null)
            return false;

        return issuedAtUtc.ToUnixTimeSeconds() < validAfterUtc.Value.ToUnixTimeSeconds();
    }
}
