using Core.Domain.Common;

namespace Core.Domain.Identity;

/// <summary>
/// A marker that one MFA challenge token (its <c>jti</c>, which is the <see cref="Entity.Id"/>) was redeemed
/// successfully. The primary key is the whole mechanism: inserting the same <c>jti</c> twice fails, so a challenge
/// can be turned into a session once, even by two parallel requests. Rows are only needed until the token itself
/// would have expired (<see cref="ExpiresAt"/>); the retention service deletes them after that.
/// </summary>
public sealed class ConsumedMfaChallenge : Entity
{
    /// <summary>When the challenge token would have expired anyway. UTC.</summary>
    public DateTimeOffset ExpiresAt { get; set; }

    /// <summary>When it was redeemed. UTC.</summary>
    public DateTimeOffset ConsumedAt { get; set; }
}
