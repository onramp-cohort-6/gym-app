namespace Core.Application.Common.Interfaces;

/// <summary>
/// The access-token revocation cutoff backed by <c>AppSettings.TokensValidAfter</c>.
/// Read by JWT bearer validation on every authenticated request — implementations must
/// serve from a short-lived in-memory cache so no database read happens per request.
/// </summary>
public interface IAccessTokenCutoff
{
    /// <summary>
    /// True when an access token issued at <paramref name="issuedAtUtc"/> predates the
    /// stored cutoff. A null cutoff (never used) revokes nothing.
    /// </summary>
    Task<bool> IsRevokedAsync(DateTimeOffset issuedAtUtc, CancellationToken cancellationToken = default);

    /// <summary>
    /// Persists <paramref name="validAfterUtc"/> as the stored cutoff and refreshes this
    /// process's cached copy before returning — the commit must be durable on return.
    /// Called by the revoke-all-sessions command BEFORE the mass refresh-token revocation
    /// and BEFORE the caller's fresh pair is issued.
    /// </summary>
    Task SetValidAfterAsync(DateTimeOffset validAfterUtc, CancellationToken cancellationToken = default);

    /// <summary>
    /// Drops the cached cutoff so the next read reloads it from the database.
    /// </summary>
    void Invalidate();
}
