using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class WorkspaceRepository : IWorkspaceRepository
{
    private readonly CoreDbContext _dbContext;
    private readonly ILogger<WorkspaceRepository> _logger;

    public WorkspaceRepository(CoreDbContext dbContext, ILogger<WorkspaceRepository> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<(List<Workspace> Items, int TotalCount)> GetPagedAsync(
        IReadOnlyCollection<Guid>? workspaceIds, string? search, PageRequest page, CancellationToken cancellationToken = default)
    {
        try
        {
            var query = _dbContext.Workspaces.AsNoTracking();

            if (workspaceIds is not null)
            {
                var ids = workspaceIds.ToList();
                query = query.Where(t => ids.Contains(t.Id));
            }

            if (search is not null)
            {
                var pattern = SearchPattern.Contains(search);
                query = query.Where(t => EF.Functions.ILike(t.Name, pattern, "\\")
                    || (t.DisplayName != null && EF.Functions.ILike(t.DisplayName, pattern, "\\")));
            }

            var total = await query.CountAsync(cancellationToken);
            var items = await query
                .OrderBy(t => t.Name)
                .ThenBy(t => t.Id)
                .Skip(page.Skip)
                .Take(page.PageSize)
                .ToListAsync(cancellationToken);
            return (items, total);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed", nameof(WorkspaceRepository), nameof(GetPagedAsync));
            throw;
        }
    }

    public async Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _dbContext.Workspaces.AnyAsync(t => t.Id == id, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed. WorkspaceId={WorkspaceId}", nameof(WorkspaceRepository), nameof(ExistsAsync), id);
            throw;
        }
    }

    public async Task<List<Workspace>> GetByIdsAsync(IEnumerable<Guid> workspaceIds, CancellationToken cancellationToken = default)
    {
        try
        {
            var ids = workspaceIds.ToList();
            return await _dbContext.Workspaces
                .AsNoTracking()
                .Where(t => ids.Contains(t.Id))
                .OrderBy(t => t.Name)
                .ThenBy(t => t.Id)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed", nameof(WorkspaceRepository), nameof(GetByIdsAsync));
            throw;
        }
    }

    public async Task<List<Workspace>> GetTrackedByIdsAsync(IReadOnlyCollection<Guid> workspaceIds, CancellationToken cancellationToken = default)
    {
        try
        {
            if (workspaceIds.Count == 0)
                return [];

            var ids = workspaceIds.ToList();
            return await _dbContext.Workspaces
                .Where(t => ids.Contains(t.Id))
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed", nameof(WorkspaceRepository), nameof(GetTrackedByIdsAsync));
            throw;
        }
    }

    public async Task<Workspace?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _dbContext.Workspaces.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed. WorkspaceId={WorkspaceId}", nameof(WorkspaceRepository), nameof(GetByIdAsync), id);
            throw;
        }
    }

    public void Add(Workspace workspace)
    {
        try
        {
            _dbContext.Workspaces.Add(workspace);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed. WorkspaceId={WorkspaceId}", nameof(WorkspaceRepository), nameof(Add), workspace.Id);
            throw;
        }
    }

    public void Remove(Workspace workspace)
    {
        try
        {
            _dbContext.Workspaces.Remove(workspace);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed. WorkspaceId={WorkspaceId}", nameof(WorkspaceRepository), nameof(Remove), workspace.Id);
            throw;
        }
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed", nameof(WorkspaceRepository), nameof(SaveChangesAsync));
            throw;
        }
    }
}
