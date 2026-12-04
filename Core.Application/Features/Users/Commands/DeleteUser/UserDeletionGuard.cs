using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Application.Features.Users.Commands.DeleteUser;

/// <summary>
/// The rules every user deletion goes through, shared by the single (<c>DELETE /users/{id}</c>) and the bulk
/// (<c>POST /users/bulk-delete</c>) command so they cannot drift: not yourself, the caller may manage that account
/// (<see cref="IUserScopeAuthorizer"/>), and never the last active platform admin.
/// </summary>
internal static class UserDeletionGuard
{
    /// <summary>Success when <paramref name="caller"/> may delete <paramref name="targetUser"/>; the refusal otherwise.</summary>
    public static async Task<Result> CheckAsync(
        CallerContext caller,
        User targetUser,
        IUserScopeAuthorizer userScopeAuthorizer,
        IUserRepository userRepository,
        CancellationToken cancellationToken)
    {
        if (caller.UserId == targetUser.Id)
            return Result.Failure(Error.Forbidden("Users.CannotDeleteSelf", "You cannot delete yourself."));

        var canManage = await userScopeAuthorizer.EnsureCanManageUserAsync(caller, targetUser, cancellationToken);
        if (!canManage.IsSuccess)
            return canManage;

        // The last-active-platform-admin invariant — a platform admin may delete another
        // platform admin, but never the final one (PlatformAdminLastOneRule).
        if (targetUser.IsPlatformAdmin)
        {
            var otherActiveAdmins = await userRepository.CountOtherActivePlatformAdminsAsync(targetUser.Id, cancellationToken);
            var lastAdminViolation = PlatformAdminLastOneRule.RemovalViolation(targetUser, otherActiveAdmins);
            if (lastAdminViolation is not null)
                return Result.Failure(lastAdminViolation);
        }

        return Result.Success();
    }
}
