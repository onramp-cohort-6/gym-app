using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Domain.Identity;

namespace Core.Application.Common.Authorization;

public sealed class UserScopeAuthorizer : IUserScopeAuthorizer
{
    public Task<Result> EnsureCanManageUserAsync(CallerContext caller, User targetUser, CancellationToken cancellationToken = default)
    {
        // Stage A batch A3 (spec Decision 4 + architect decision 5): identity writes are
        // platform-admin only. Workspace admins manage memberships through
        // /workspaces/{id}/members/* — they never touch shared identity fields.
        if (caller.IsPlatformAdmin)
            return Task.FromResult(Result.Success());

        // Platform-admin accounts are untouchable by anyone below platform admin —
        // checked before the generic gate so the caller gets the specific, stable code.
        if (targetUser.IsPlatformAdmin)
        {
            return Task.FromResult(Result.Failure(Error.Forbidden(
                "Users.TargetIsPlatformAdmin",
                "Only a platform admin can manage a platform admin's account.")));
        }

        return Task.FromResult(Result.Failure(Error.Forbidden(
            "Users.PlatformAdminOnly",
            "Only a platform admin can manage user accounts.")));
    }
}
