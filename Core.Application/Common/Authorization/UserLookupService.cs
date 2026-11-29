using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Application.Common.Authorization;

public sealed class UserLookupService(IUserRepository userRepository) : IUserLookupService
{
    public async Task<Result<User>> GetByIdWithRoleOrNotFoundAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByIdWithRoleAsync(userId, cancellationToken);
        if (user is null || user.IsDeleted)
        {
            return Result<User>.Failure(Error.NotFound("Users.NotFound", "User not found."));
        }

        return Result<User>.Success(user);
    }
}
