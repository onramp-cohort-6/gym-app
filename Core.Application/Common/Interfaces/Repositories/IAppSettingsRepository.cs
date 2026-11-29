using Core.Domain.Identity;

namespace Core.Application.Common.Interfaces.Repositories;

public interface IAppSettingsRepository
{
    /// <summary>
    /// Reads the single <see cref="AppSettings"/> row. Seeded at migration time via
    /// <c>AppSettings.SingletonId</c> — always present, never null in a correctly migrated
    /// database.
    /// </summary>
    Task<AppSettings> GetAsync(CancellationToken cancellationToken = default);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
