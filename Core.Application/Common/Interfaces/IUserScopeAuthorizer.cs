using Core.Application.Common;
using Core.Domain.Identity;

namespace Core.Application.Common.Interfaces;

public interface IUserScopeAuthorizer
{
    Task<Result> EnsureCanManageUserAsync(CallerContext caller, User targetUser, CancellationToken cancellationToken = default);
}
