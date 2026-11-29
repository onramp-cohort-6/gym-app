using Microsoft.EntityFrameworkCore;
using Core.Application.Common;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Account.Commands.DeactivateAccount;
using Core.Application.Features.Profile.Commands.DeleteAvatar;
using Core.Application.Features.Users.Commands.DeleteUser;
using Core.Application.Features.Users.Commands.ResetPassword;
using Core.Application.Features.Users.Commands.RestoreUser;
using Core.Application.Features.Users.Commands.UpdateUser;
using Core.Domain.Identity;
using Core.Infrastructure.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Integration tests for the platform-admin account guards:
///   (B) the last active platform admin can never be deactivated or deleted, and
///   (C) a non-platform-admin caller can never act on a platform-admin target —
///       every such attempt must fail with <c>Users.TargetIsPlatformAdmin</c>.
///
/// The shared test database accumulates platform admins seeded by other test classes,
/// so the last-admin tests first retire every platform admin except the ones under
/// test (<see cref="RetireOtherPlatformAdminsAsync"/>), making the count deterministic.
/// </summary>
[Collection("Integration")]
public sealed class PlatformAdminProtectionTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private const string KnownPassword = "Str0ng!Passw0rd#1";
    private static readonly PasswordHasher StaticPasswordHasher = new();

    // ── (B) Last platform admin ────────────────────────────────────────────────

    /// <summary>
    /// The only active platform admin must not be able to deactivate their own account —
    /// that would leave the installation with nobody able to perform platform operations.
    /// </summary>
    [Fact]
    public async Task Last_platform_admin_cannot_deactivate_self()
    {
        var platformAdmin = await SeedPlatformAdminAsync();
        await RetireOtherPlatformAdminsAsync(platformAdmin.Id);

        await using var ctx = As(platformAdmin.Id, platformAdmin.Email);
        var result = await ctx.Sender.Send(new DeactivateAccountCommand());

        Assert.False(result.IsSuccess);
        Assert.Equal("PlatformAdmin.LastOne", result.Error.Code);
        Assert.Equal(ErrorType.Conflict, result.Error.Type);

        await using var db = SeedDb();
        Assert.True(db.Users.Single(u => u.Id == platformAdmin.Id).IsActive);
    }

    /// <summary>
    /// With a second active platform admin present, self-deactivation is allowed —
    /// the invariant only protects the LAST one.
    /// </summary>
    [Fact]
    public async Task Platform_admin_can_deactivate_self_when_another_admin_is_active()
    {
        var platformAdmin = await SeedPlatformAdminAsync();
        var otherAdmin = await SeedPlatformAdminAsync();
        await RetireOtherPlatformAdminsAsync(platformAdmin.Id, otherAdmin.Id);

        await using var ctx = As(platformAdmin.Id, platformAdmin.Email);
        var result = await ctx.Sender.Send(new DeactivateAccountCommand());

        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error.Message}");

        await using var db = SeedDb();
        Assert.False(db.Users.Single(u => u.Id == platformAdmin.Id).IsActive);
        Assert.True(db.Users.Single(u => u.Id == otherAdmin.Id).IsActive);
    }

    /// <summary>
    /// A platform admin may delete another platform admin while at least one other
    /// active platform admin remains — the guard counts active, non-deleted, flagged
    /// users, and the caller is always one of them.
    /// </summary>
    [Fact]
    public async Task Platform_admin_can_delete_another_platform_admin_when_not_last()
    {
        var caller = await SeedPlatformAdminAsync();
        var target = await SeedPlatformAdminAsync();
        await RetireOtherPlatformAdminsAsync(caller.Id, target.Id);

        await using var ctx = As(caller.Id, caller.Email);
        var result = await ctx.Sender.Send(new DeleteUserCommand(target.Id));

        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error.Message}");

        await using var db = SeedDb();
        var stored = db.Users.Single(u => u.Id == target.Id);
        Assert.True(stored.IsDeleted);
        Assert.False(stored.IsActive);
    }

    /// <summary>
    /// The count behind the last-admin rule must only consider active, non-deleted,
    /// flagged users — an inactive or deleted platform admin is not a safety net.
    /// </summary>
    [Fact]
    public async Task Last_admin_count_ignores_inactive_and_deleted_platform_admins()
    {
        var activeAdmin = await SeedPlatformAdminAsync();
        var inactiveAdmin = await SeedPlatformAdminAsync();
        var deletedAdmin = await SeedPlatformAdminAsync();
        await RetireOtherPlatformAdminsAsync(activeAdmin.Id, inactiveAdmin.Id, deletedAdmin.Id);

        await using (var db = SeedDb())
        {
            db.Users.Single(u => u.Id == inactiveAdmin.Id).IsActive = false;
            var deleted = db.Users.Single(u => u.Id == deletedAdmin.Id);
            deleted.IsDeleted = true;
            deleted.IsActive = false;
            await db.SaveChangesAsync();
        }

        await using var ctx = As(activeAdmin.Id, activeAdmin.Email);
        var repo = ctx.Get<IUserRepository>();

        // activeAdmin is the only ACTIVE, non-deleted platform admin besides itself —
        // excluding it leaves zero.
        Assert.Equal(0, await repo.CountOtherActivePlatformAdminsAsync(activeAdmin.Id));
        // Including any of the three as "other" still leaves only the active one counted.
        Assert.Equal(1, await repo.CountOtherActivePlatformAdminsAsync(inactiveAdmin.Id));
        Assert.Equal(1, await repo.CountOtherActivePlatformAdminsAsync(deletedAdmin.Id));
    }

    // ── (C) Platform-admin account protection ─────────────────────────────────

    /// <summary>
    /// A workspace Admin holds every permission in the catalog, yet still cannot reset a
    /// platform admin's password — identity writes on a platform admin are platform-admin
    /// only, enforced once inside <c>UserScopeAuthorizer</c>.
    /// </summary>
    [Fact]
    public async Task Workspace_admin_cannot_reset_password_of_platform_admin()
    {
        var admin = await SeedWorkspaceAdminAsync();
        var platformAdmin = await SeedPlatformAdminAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new ResetPasswordCommand(platformAdmin.Id, "N3w!Passw0rd#Strong"));

        Assert.False(result.IsSuccess);
        Assert.Equal("Users.TargetIsPlatformAdmin", result.Error.Code);
        Assert.Equal(ErrorType.Forbidden, result.Error.Type);
    }

    /// <summary>A workspace Admin cannot edit a platform admin's profile.</summary>
    [Fact]
    public async Task Workspace_admin_cannot_update_platform_admin()
    {
        var admin = await SeedWorkspaceAdminAsync();
        var platformAdmin = await SeedPlatformAdminAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new UpdateUserCommand(
            platformAdmin.Id, FirstName: "Hijacked", LastName: null, RoleId: null, WorkspaceId: null,
            ProfilePicUrl: null, IsActive: null, Username: null, DateOfBirth: null,
            Addresses: null, SocialLinks: null, PhoneNumbers: null));

        Assert.False(result.IsSuccess);
        Assert.Equal("Users.TargetIsPlatformAdmin", result.Error.Code);
    }

    /// <summary>A workspace Admin cannot deactivate a platform admin.</summary>
    [Fact]
    public async Task Workspace_admin_cannot_deactivate_platform_admin()
    {
        var admin = await SeedWorkspaceAdminAsync();
        var platformAdmin = await SeedPlatformAdminAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new UpdateUserCommand(
            platformAdmin.Id, FirstName: null, LastName: null, RoleId: null, WorkspaceId: null,
            ProfilePicUrl: null, IsActive: false, Username: null, DateOfBirth: null,
            Addresses: null, SocialLinks: null, PhoneNumbers: null));

        Assert.False(result.IsSuccess);
        Assert.Equal("Users.TargetIsPlatformAdmin", result.Error.Code);

        await using var db = SeedDb();
        Assert.True(db.Users.Single(u => u.Id == platformAdmin.Id).IsActive);
    }

    /// <summary>A workspace Admin cannot delete a platform admin.</summary>
    [Fact]
    public async Task Workspace_admin_cannot_delete_platform_admin()
    {
        var admin = await SeedWorkspaceAdminAsync();
        var platformAdmin = await SeedPlatformAdminAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new DeleteUserCommand(platformAdmin.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal("Users.TargetIsPlatformAdmin", result.Error.Code);
    }

    /// <summary>A workspace Admin cannot restore (undelete) a platform admin.</summary>
    [Fact]
    public async Task Workspace_admin_cannot_restore_platform_admin()
    {
        var admin = await SeedWorkspaceAdminAsync();
        var platformAdmin = await SeedPlatformAdminAsync();

        await using (var db = SeedDb())
        {
            var row = db.Users.Single(u => u.Id == platformAdmin.Id);
            row.IsDeleted = true;
            row.IsActive = false;
            await db.SaveChangesAsync();
        }

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new RestoreUserCommand(platformAdmin.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal("Users.TargetIsPlatformAdmin", result.Error.Code);
    }

    /// <summary>A workspace Admin cannot delete a platform admin's avatar either.</summary>
    [Fact]
    public async Task Workspace_admin_cannot_delete_platform_admin_avatar()
    {
        var admin = await SeedWorkspaceAdminAsync();
        var platformAdmin = await SeedPlatformAdminAsync();

        await using var ctx = As(admin.Id, admin.Email);
        var result = await ctx.Sender.Send(new DeleteAvatarCommand(platformAdmin.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal("Users.TargetIsPlatformAdmin", result.Error.Code);
    }

    /// <summary>
    /// The protection is one-directional: a platform admin can still manage ordinary
    /// users exactly as before.
    /// </summary>
    [Fact]
    public async Task Platform_admin_can_still_manage_normal_users()
    {
        var platformAdmin = await SeedPlatformAdminAsync();
        var target = await SeedRegularUserAsync();

        await using var ctx = As(platformAdmin.Id, platformAdmin.Email);
        var reset = await ctx.Sender.Send(new ResetPasswordCommand(target.Id, "N3w!Passw0rd#Strong"));
        Assert.True(reset.IsSuccess, $"Expected success but got: {reset.Error.Message}");

        var update = await ctx.Sender.Send(new UpdateUserCommand(
            target.Id, FirstName: "Updated", LastName: null, RoleId: null, WorkspaceId: null,
            ProfilePicUrl: null, IsActive: null, Username: null, DateOfBirth: null,
            Addresses: null, SocialLinks: null, PhoneNumbers: null));
        Assert.True(update.IsSuccess, $"Expected success but got: {update.Error.Message}");
    }

    /// <summary>
    /// A platform admin acting on ANOTHER platform admin stays allowed — the last-admin
    /// rule (not the scope authorizer) is what protects the final account.
    /// </summary>
    [Fact]
    public async Task Platform_admin_can_act_on_another_platform_admin()
    {
        var caller = await SeedPlatformAdminAsync();
        var target = await SeedPlatformAdminAsync();
        await RetireOtherPlatformAdminsAsync(caller.Id, target.Id);

        await using var ctx = As(caller.Id, caller.Email);
        var result = await ctx.Sender.Send(new ResetPasswordCommand(target.Id, "N3w!Passw0rd#Strong"));

        Assert.True(result.IsSuccess, $"Expected success but got: {result.Error.Message}");
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    /// <summary>
    /// A platform-admin user with a real password hash. <c>As()</c> auto-provisions the
    /// Personal workspace + membership on first use, like every other seeded user.
    /// </summary>
    private async Task<User> SeedPlatformAdminAsync()
    {
        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            Email = $"pa-{Uid()}@test.local",
            FirstName = "Platform",
            LastName = "Admin",
            PasswordHash = StaticPasswordHasher.HashPassword(KnownPassword),
            IsPlatformAdmin = true,
            IsActive = true,
            EmailVerified = true,
            Mfa = new MfaSettings { UserId = userId },
            Notifications = new NotificationSettings { UserId = userId },
        };

        await using var db = SeedDb();
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    /// <summary>
    /// A workspace Admin (Level-1 role — holds the whole permission catalog) who is NOT a
    /// platform admin: the strongest possible non-platform caller for the (C) tests.
    /// </summary>
    private async Task<User> SeedWorkspaceAdminAsync()
    {
        var workspace = new Workspace { Id = Guid.NewGuid(), Name = $"ws-{Uid()}" };
        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            Email = $"wsa-{Uid()}@test.local",
            FirstName = "Workspace",
            LastName = "Admin",
            PasswordHash = StaticPasswordHasher.HashPassword(KnownPassword),
            IsActive = true,
            EmailVerified = true,
            Mfa = new MfaSettings { UserId = userId },
            Notifications = new NotificationSettings { UserId = userId },
        };

        await using var db = SeedDb();
        db.Workspaces.Add(workspace);
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            WorkspaceId = workspace.Id,
            RoleId = AdminRoleId,
            IsActive = true,
            JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
        return user;
    }

    private async Task<User> SeedRegularUserAsync()
    {
        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            Email = $"reg-{Uid()}@test.local",
            FirstName = "Regular",
            LastName = "User",
            PasswordHash = StaticPasswordHasher.HashPassword(KnownPassword),
            IsActive = true,
            EmailVerified = true,
            Mfa = new MfaSettings { UserId = userId },
            Notifications = new NotificationSettings { UserId = userId },
        };

        await using var db = SeedDb();
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    /// <summary>
    /// Soft-retires every platform admin except the given ids so the last-admin count is
    /// deterministic no matter what other tests seeded before this one ran.
    /// </summary>
    private async Task RetireOtherPlatformAdminsAsync(params Guid[] keepActiveIds)
    {
        await using var db = SeedDb();
        await db.Users
            .Where(u => u.IsPlatformAdmin && !keepActiveIds.Contains(u.Id))
            .ExecuteUpdateAsync(s => s
                .SetProperty(u => u.IsActive, false)
                .SetProperty(u => u.IsDeleted, true));
    }
}
