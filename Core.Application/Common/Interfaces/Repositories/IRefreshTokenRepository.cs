using Core.Domain.Identity;

namespace Core.Application.Common.Interfaces.Repositories;

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default);
    Task RevokeAllForUserAsync(Guid userId, DateTimeOffset revokedAt, CancellationToken cancellationToken = default);

    /// <summary>Active (non-revoked, non-expired) sessions for a user — one row per session.</summary>
    Task<List<RefreshToken>> GetActiveByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>The active row for a given session, scoped to its owning user.</summary>
    Task<RefreshToken?> GetActiveBySessionIdAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken = default);

    Task RevokeAllForUserExceptSessionAsync(Guid userId, Guid exceptSessionId, DateTimeOffset revokedAt, CancellationToken cancellationToken = default);

    /// <summary>
    /// Set-based revocation of EVERY unrevoked refresh token across all users — the
    /// revoke-all-sessions emergency path. Executes as a single UPDATE (no rows are
    /// materialized), so audit columns are stamped explicitly rather than by the
    /// change tracker. Returns the number of rows revoked.
    /// </summary>
    Task<int> RevokeAllActiveAsync(DateTimeOffset revokedAt, string? revokedBy, CancellationToken cancellationToken = default);

    /// <summary>
    /// Atomically revokes one token only if it is still unrevoked (a single conditional UPDATE).
    /// False means another request already rotated it — the caller treats that as reuse.
    /// </summary>
    Task<bool> TryRevokeAsync(Guid tokenId, DateTimeOffset revokedAt, CancellationToken cancellationToken = default);

    void Add(RefreshToken refreshToken);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
