using Core.Domain.Identity;

namespace Core.Application.Common.Interfaces;

/// <summary>
/// Issues/validates the short-lived MFA challenge token handed to a client between
/// "password verified" and "MFA verified". Deliberately NOT a normal access token: signed
/// with a distinct audience so the global JwtBearer pipeline rejects it everywhere except
/// the dedicated verify endpoint, which validates it manually.
/// </summary>
public interface IMfaChallengeTokenService
{
    /// <summary>
    /// <paramref name="availableChannels"/>/<paramref name="preferredChannel"/> are embedded as
    /// claims purely so a client can decode the token and render channel-choice UI without an
    /// extra round trip. They are never read back by <see cref="ValidateChallengeToken"/> and
    /// must never be trusted server-side — a channel can be disabled between challenge issuance
    /// and verification, so callers must always re-check the live <c>User</c> row.
    /// </summary>
    string GenerateChallengeToken(Guid userId, IReadOnlyList<MfaChannel> availableChannels, MfaChannel preferredChannel);

    /// <summary>Returns the challenged user's id if the token is valid, otherwise null.</summary>
    Guid? ValidateChallengeToken(string token);

    /// <summary>
    /// Like <see cref="ValidateChallengeToken"/> but also returns the token's <c>jti</c> and expiry, which the verify step
    /// uses to make a challenge single-use (see <c>IConsumedMfaChallengeRepository</c>). Null when the token is invalid.
    /// </summary>
    MfaChallengeInfo? ValidateChallenge(string token);
}

/// <summary>The verified identity of an MFA challenge token.</summary>
/// <param name="UserId">The challenged user.</param>
/// <param name="TokenId">The token's unique <c>jti</c>.</param>
/// <param name="ExpiresAt">When the token expires (UTC).</param>
public sealed record MfaChallengeInfo(Guid UserId, Guid TokenId, DateTimeOffset ExpiresAt);
