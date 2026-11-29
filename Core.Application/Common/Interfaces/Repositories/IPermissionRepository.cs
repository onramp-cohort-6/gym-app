using Core.Domain.Identity;

namespace Core.Application.Common.Interfaces.Repositories;

public interface IPermissionRepository
{
    Task<List<Permission>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<List<Permission>> GetByNamesAsync(IEnumerable<string> names, CancellationToken cancellationToken = default);
}
