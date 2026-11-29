using Core.Domain.Identity;

namespace Core.Application.Common.Interfaces.Repositories;

public interface IAppIntegrationRepository
{
    Task<List<AppIntegration>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Tracked (not <c>AsNoTracking</c>) — callers that mutate and save use this.</summary>
    Task<AppIntegration?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Looked up by the immutable <see cref="AppIntegration.Code"/> — used by
    /// <c>IAppIntegrationSettingsProvider</c> at runtime, never by an admin-facing handler.</summary>
    Task<AppIntegration?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
