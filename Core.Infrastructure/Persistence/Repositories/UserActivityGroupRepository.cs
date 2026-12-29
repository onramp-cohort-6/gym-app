using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Domain.Activity;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class UserActivityGroupRepository : IUserActivityGroupRepository
{
    private readonly CoreDbContext _db;
    private readonly ILogger<UserActivityGroupRepository> _logger;

    public UserActivityGroupRepository(CoreDbContext db, ILogger<UserActivityGroupRepository> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<(IReadOnlyList<UserActivityGroup> Groups, bool HasMore)> GetPagedAsync(
        Guid userId,
        int activityIndex,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var index = activityIndex < 1 ? 1 : activityIndex;
            var fetch = pageSize + 1;

            var groups = await _db.UserActivityGroups
                .AsNoTracking()
                .Include(g => g.Events)
                .Where(g => g.UserId == userId)
                .OrderByDescending(g => g.Date)
                .Skip(PageRequest.SkipFor(index, pageSize))
                .Take(fetch)
                .ToListAsync(cancellationToken);

            var hasMore = groups.Count > pageSize;
            return (groups.Take(pageSize).ToList(), hasMore);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed. UserId={UserId}, ActivityIndex={ActivityIndex}, PageSize={PageSize}", nameof(UserActivityGroupRepository), nameof(GetPagedAsync), userId, activityIndex, pageSize);
            throw;
        }
    }

    public void Add(UserActivityGroup group)
    {
        try
        {
            _db.UserActivityGroups.Add(group);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed. GroupId={GroupId}", nameof(UserActivityGroupRepository), nameof(Add), group.Id);
            throw;
        }
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await _db.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed", nameof(UserActivityGroupRepository), nameof(SaveChangesAsync));
            throw;
        }
    }
}
