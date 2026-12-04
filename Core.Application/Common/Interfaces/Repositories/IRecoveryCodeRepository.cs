using Core.Domain.Identity;

namespace Core.Application.Common.Interfaces.Repositories;

public interface IRecoveryCodeRepository
{
    Task<RecoveryCode?> GetUnusedByHashAsync(Guid userId, string codeHash, CancellationToken cancellationToken = default);
    /// <summary>Marks the recovery code used in one conditional UPDATE (only while <c>UsedAt</c> is null); true when THIS call spent it, so one code cannot sign in twice in parallel.</summary>
    Task<bool> TryConsumeAsync(Guid codeId, CancellationToken cancellationToken = default);
    Task<bool> HasAnyUnusedAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<int> CountUnusedAsync(Guid userId, CancellationToken cancellationToken = default);
    Task RemoveAllForUserAsync(Guid userId, CancellationToken cancellationToken = default);
    void AddRange(IEnumerable<RecoveryCode> codes);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
