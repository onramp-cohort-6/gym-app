using Core.Domain.Identity;

namespace Core.Application.Common.Authorization;

/// <summary>
/// The last-platform-admin invariant: the system must never be left with zero active
/// platform admins. "Active platform admin" means <see cref="User.IsPlatformAdmin"/> on a
/// user that is <see cref="User.IsActive"/> and not <see cref="User.IsDeleted"/> — the same
/// triple <c>CallerContextService</c> requires before anyone can act as one.
///
/// Shared by every path that can deactivate or delete a user (<c>UpdateUserCommandHandler</c>,
/// <c>DeleteUserCommandHandler</c>, <c>DeactivateAccountCommandHandler</c>) so they cannot
/// drift — mirroring <see cref="WorkspaceSoleAdminRule"/> for workspace admins.
/// </summary>
public static class PlatformAdminLastOneRule
{
    /// <summary>
    /// Returns the <c>PlatformAdmin.LastOne</c> conflict when removing <paramref name="target"/>
    /// (deactivate or delete) would leave no active platform admin; null otherwise.
    /// <paramref name="otherActivePlatformAdmins"/> must come from
    /// <c>IUserRepository.CountOtherActivePlatformAdminsAsync(target.Id)</c> — it already
    /// excludes the target and counts only active, non-deleted, flagged users.
    /// </summary>
    public static Error? RemovalViolation(User target, int otherActivePlatformAdmins)
    {
        var targetIsLastActivePlatformAdmin =
            target.IsPlatformAdmin && target.IsActive && !target.IsDeleted && otherActivePlatformAdmins == 0;

        return targetIsLastActivePlatformAdmin
            ? Error.Conflict(
                "PlatformAdmin.LastOne",
                "This is the last active platform admin — another platform admin must be active before this account can be deactivated or deleted.")
            : null;
    }
}
