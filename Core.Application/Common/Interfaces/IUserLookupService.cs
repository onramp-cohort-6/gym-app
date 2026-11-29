using Core.Application.Common;
using Core.Domain.Identity;

namespace Core.Application.Common.Interfaces;

public interface IUserLookupService
{
    Task<Result<User>> GetByIdWithRoleOrNotFoundAsync(Guid userId, CancellationToken cancellationToken = default);
}
