using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class PermissionRepository : IPermissionRepository
{
    private readonly CoreDbContext _dbContext;
    private readonly ILogger<PermissionRepository> _logger;

    public PermissionRepository(CoreDbContext dbContext, ILogger<PermissionRepository> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<List<Permission>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await _dbContext.Permissions
                .AsNoTracking()
                .OrderBy(p => p.Name)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed", nameof(PermissionRepository), nameof(GetAllAsync));
            throw;
        }
    }

    public async Task<List<Permission>> GetByNamesAsync(IEnumerable<string> names, CancellationToken cancellationToken = default)
    {
        try
        {
            var list = names.ToList();
            return await _dbContext.Permissions
                .AsNoTracking()
                .Where(p => list.Contains(p.Name))
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed", nameof(PermissionRepository), nameof(GetByNamesAsync));
            throw;
        }
    }
}
