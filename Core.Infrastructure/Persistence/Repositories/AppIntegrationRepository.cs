using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class AppIntegrationRepository(CoreDbContext dbContext, ILogger<AppIntegrationRepository> logger) : IAppIntegrationRepository
{
    public async Task<List<AppIntegration>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.AppIntegrations.AsNoTracking().OrderBy(i => i.Name).ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed", nameof(AppIntegrationRepository), nameof(GetAllAsync));
            throw;
        }
    }

    public async Task<AppIntegration?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.AppIntegrations.FirstOrDefaultAsync(i => i.Id == id, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. Id={Id}", nameof(AppIntegrationRepository), nameof(GetByIdAsync), id);
            throw;
        }
    }

    public async Task<AppIntegration?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.AppIntegrations.AsNoTracking().FirstOrDefaultAsync(i => i.Code == code, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. Code={Code}", nameof(AppIntegrationRepository), nameof(GetByCodeAsync), code);
            throw;
        }
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed", nameof(AppIntegrationRepository), nameof(SaveChangesAsync));
            throw;
        }
    }
}
