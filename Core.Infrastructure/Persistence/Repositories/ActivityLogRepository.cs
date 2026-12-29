using Core.Application.Common.Paging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Audit;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class ActivityLogRepository(CoreDbContext dbContext, ILogger<ActivityLogRepository> logger) : IActivityLogRepository
{
    public void Add(ActivityLog log)
    {
        try
        {
            dbContext.ActivityLogs.Add(log);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. LogId={LogId}", nameof(ActivityLogRepository), nameof(Add), log.Id);
            throw;
        }
    }

    public async Task<(List<ActivityLog> Items, int TotalCount)> SearchAsync(
        Guid? userId,
        IReadOnlyCollection<Guid>? workspaceIds,
        string? entityType,
        Guid? entityId,
        string? action,
        DateTimeOffset? from,
        DateTimeOffset? to,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 50;

            var query = dbContext.ActivityLogs.AsQueryable();

            if (userId is not null)
            {
                query = query.Where(x => x.UserId == userId);
            }

            if (workspaceIds is not null)
            {
                query = query.Where(x => x.WorkspaceId != null && workspaceIds.Contains(x.WorkspaceId.Value));
            }

            if (!string.IsNullOrWhiteSpace(entityType))
            {
                query = query.Where(x => x.EntityType == entityType);
            }

            if (entityId is not null)
            {
                query = query.Where(x => x.EntityId == entityId);
            }

            if (!string.IsNullOrWhiteSpace(action))
            {
                query = query.Where(x => x.Action == action);
            }

            if (from is not null)
            {
                query = query.Where(x => x.CreatedAt >= from);
            }

            if (to is not null)
            {
                query = query.Where(x => x.CreatedAt <= to);
            }

            var total = await query.CountAsync(cancellationToken);

            var items = await query
                .OrderByDescending(x => x.CreatedAt)
                .Skip(PageRequest.SkipFor(page, pageSize))
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            return (items, total);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. UserId={UserId}, EntityType={EntityType}, EntityId={EntityId}, Action={Action}, Page={Page}, PageSize={PageSize}", nameof(ActivityLogRepository), nameof(SearchAsync), userId, entityType, entityId, action, page, pageSize);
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
            logger.LogError(ex, "{Repository}.{Method} failed", nameof(ActivityLogRepository), nameof(SaveChangesAsync));
            throw;
        }
    }
}
