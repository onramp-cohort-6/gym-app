using Core.Domain.Identity;

namespace Core.Application.Common.Interfaces.Repositories;

public interface IMfaOneTimeCodeRepository
{
    /// <summary>Looks up an unused, unexpired code by its hash — mirrors IRecoveryCodeRepository/IRefreshTokenRepository's hash-lookup pattern.</summary>
    Task<MfaOneTimeCode?> GetValidByHashAsync(Guid userId, MfaChannel channel, string codeHash, CancellationToken cancellationToken = default);
    /// <summary>Newest creation time and the count since <paramref name="since"/> of the user's codes on one channel (for the configurable send limits).</summary>
    Task<(DateTimeOffset? Latest, int CountSince)> GetSendStatsAsync(Guid userId, MfaChannel channel, DateTimeOffset since, CancellationToken cancellationToken = default);

    /// <summary>Marks the code used in one conditional UPDATE (only while <c>UsedAt</c> is null and it has not expired); true when THIS call spent it, so a code cannot be redeemed twice in parallel.</summary>
    Task<bool> TryConsumeAsync(Guid codeId, CancellationToken cancellationToken = default);

    void Add(MfaOneTimeCode code);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
