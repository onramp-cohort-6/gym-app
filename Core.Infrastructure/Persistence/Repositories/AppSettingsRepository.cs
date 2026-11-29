using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class AppSettingsRepository(CoreDbContext dbContext, ILogger<AppSettingsRepository> logger) : IAppSettingsRepository
{
    public async Task<AppSettings> GetAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.AppSettings.SingleAsync(x => x.Id == AppSettings.SingletonId, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed", nameof(AppSettingsRepository), nameof(GetAsync));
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
            logger.LogError(ex, "{Repository}.{Method} failed", nameof(AppSettingsRepository), nameof(SaveChangesAsync));
            throw;
        }
    }
}
