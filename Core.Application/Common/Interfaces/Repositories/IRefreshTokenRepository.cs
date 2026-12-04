using Core.Application.Common;
using Core.Application.Common.Models;
using Core.Domain.Identity;

namespace Core.Application.Common.Interfaces.Repositories;

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default);
    /// <summary>Revokes every unrevoked token of the user, recording <paramref name="reason"/>. Tracked; the caller saves.</summary>
    Task RevokeAllForUserAsync(
        Guid userId, DateTimeOffset revokedAt, RefreshTokenRevokedReason reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// The user's most recent refresh-token rows (one per login or rotation, whatever their state) since
    /// <paramref name="since"/>: at most <paramref name="take"/>, newest first. Read-only input for the new-device login
    /// check, scoped to <paramref name="userId"/> so it can never return another user's rows.
    /// </summary>
    Task<List<SessionRotationSample>> GetRecentSamplesForUserAsync(
        Guid userId, DateTimeOffset since, int take, CancellationToken cancellationToken = default);

    /// <summary>Active (non-revoked, non-expired) sessions for a user, newest first — one row per session, a no-tracking projection (never the token hash).</summary>
    Task<List<ActiveSessionRow>> ListActiveSessionsAsync(Guid userId, CancellationToken cancellationToken = default);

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

    /// <summary>
    /// The rotation chain rows (login and every refresh) of the given sessions of ONE user since
    /// <paramref name="since"/>, newest first and capped — read-only input for the session anomaly
    /// rule. Scoped to <paramref name="userId"/>, so it can never return another user's rows.
    /// </summary>
    Task<List<SessionRotationSample>> GetRotationSamplesAsync(
        Guid userId, IReadOnlyCollection<Guid> sessionIds, DateTimeOffset since, CancellationToken cancellationToken = default);

    void Add(RefreshToken refreshToken);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
