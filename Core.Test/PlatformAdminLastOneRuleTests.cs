using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Domain.Identity;
using Xunit;

namespace Core.Test;

/// <summary>
/// Pure unit tests for <see cref="PlatformAdminLastOneRule"/> — the invariant that the
/// system never ends up with zero active platform admins. The count itself is produced
/// by <c>IUserRepository.CountOtherActivePlatformAdminsAsync</c> (integration-tested in
/// <see cref="PlatformAdminProtectionTests"/>); this file pins the decision table.
/// </summary>
public sealed class PlatformAdminLastOneRuleTests
{
    private static User Target(bool isPlatformAdmin = true, bool isActive = true, bool isDeleted = false) => new()
    {
        Id = Guid.NewGuid(),
        Email = "target@test.local",
        PasswordHash = "x",
        IsPlatformAdmin = isPlatformAdmin,
        IsActive = isActive,
        IsDeleted = isDeleted,
        Mfa = new MfaSettings(),
        Notifications = new NotificationSettings(),
    };

    [Fact]
    public void Last_active_platform_admin_is_refused()
    {
        var violation = PlatformAdminLastOneRule.RemovalViolation(Target(), otherActivePlatformAdmins: 0);

        Assert.NotNull(violation);
        Assert.Equal("PlatformAdmin.LastOne", violation!.Code);
        Assert.Equal(ErrorType.Conflict, violation.Type);
    }

    [Fact]
    public void Removal_is_allowed_when_another_active_admin_exists()
    {
        Assert.Null(PlatformAdminLastOneRule.RemovalViolation(Target(), otherActivePlatformAdmins: 1));
        Assert.Null(PlatformAdminLastOneRule.RemovalViolation(Target(), otherActivePlatformAdmins: 5));
    }

    [Fact]
    public void Inactive_target_is_not_guarded()
    {
        // Already inactive — removing it changes nothing about the active-admin count.
        Assert.Null(PlatformAdminLastOneRule.RemovalViolation(Target(isActive: false), otherActivePlatformAdmins: 0));
    }

    [Fact]
    public void Deleted_target_is_not_guarded()
    {
        Assert.Null(PlatformAdminLastOneRule.RemovalViolation(Target(isDeleted: true), otherActivePlatformAdmins: 0));
    }

    [Fact]
    public void Non_platform_admin_target_is_not_guarded()
    {
        Assert.Null(PlatformAdminLastOneRule.RemovalViolation(Target(isPlatformAdmin: false), otherActivePlatformAdmins: 0));
    }
}
