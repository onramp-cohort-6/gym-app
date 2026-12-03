using Core.Domain.Identity;

namespace Core.Application.Common.Interfaces.Repositories;

public interface IPushDeviceRepository
{
    /// <summary>The user's devices, newest registration first (not tracked).</summary>
    Task<List<PushDevice>> ListByUserAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>The device with this token, whoever owns it (tracked), or <c>null</c>.</summary>
    Task<PushDevice?> GetByTokenAsync(string token, CancellationToken cancellationToken = default);

    /// <summary>The user's own device by id (tracked), or <c>null</c> (also when it belongs to someone else).</summary>
    Task<PushDevice?> GetOwnedAsync(Guid userId, Guid deviceId, CancellationToken cancellationToken = default);

    Task<int> CountByUserAsync(Guid userId, CancellationToken cancellationToken = default);

    void Add(PushDevice device);

    void Remove(PushDevice device);

    /// <summary>Deletes the rows immediately (used for pruning tokens the provider rejected); returns how many went.</summary>
    Task<int> DeleteByIdsAsync(IReadOnlyCollection<Guid> deviceIds, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves, turning a hit on the unique token index (a concurrent registration of the same token; a lost race)
    /// into a 409 <c>PushDevice.AlreadyRegistered</c>. Any other failure throws.
    /// </summary>
    Task<Result> SaveChangesAsRegistrationResultAsync(CancellationToken cancellationToken = default);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
