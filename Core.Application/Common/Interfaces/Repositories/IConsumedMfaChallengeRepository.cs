namespace Core.Application.Common.Interfaces.Repositories;

/// <summary>Remembers which MFA challenge tokens were already redeemed, so a challenge becomes a session only once.</summary>
public interface IConsumedMfaChallengeRepository
{
    /// <summary>
    /// Records the challenge (<paramref name="jti"/>) as redeemed and returns true; returns false when it was already
    /// recorded, including by a parallel request (the primary key decides, so exactly one caller wins). Saves on its own.
    /// </summary>
    Task<bool> TryConsumeAsync(Guid jti, DateTimeOffset expiresAt, CancellationToken cancellationToken = default);
}
