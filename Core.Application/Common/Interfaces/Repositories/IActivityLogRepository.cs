using Core.Domain.Audit;

namespace Core.Application.Common.Interfaces.Repositories;

public interface IActivityLogRepository
{
    void Add(ActivityLog log);

    Task<(List<ActivityLog> Items, int TotalCount)> SearchAsync(
        Guid? userId,
        IReadOnlyCollection<Guid>? workspaceIds,
        string? entityType,
        Guid? entityId,
        string? action,
        DateTimeOffset? from,
        DateTimeOffset? to,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
