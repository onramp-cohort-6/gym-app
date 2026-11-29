using Core.Domain.Activity;

namespace Core.Application.Common.Interfaces.Repositories;

public interface IUserActivityGroupRepository
{
    Task<(IReadOnlyList<UserActivityGroup> Groups, bool HasMore)> GetPagedAsync(
        Guid userId,
        int activityIndex,
        int pageSize,
        CancellationToken cancellationToken = default);

    void Add(UserActivityGroup group);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
