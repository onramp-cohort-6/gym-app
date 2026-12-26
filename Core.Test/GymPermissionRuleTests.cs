using Core.Application.Common.Authorization;
using Core.Application.Common.Interfaces;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Xunit;

namespace Core.Test;

/// <summary>Only a Managed workspace acts as a gym: the permission rule and the gym admin guard. No database needed.</summary>
public sealed class GymPermissionRuleTests
{
    private static readonly string[] RolePermissions =
        [PermissionCatalog.Names.UsersRead, PermissionCatalog.Names.DashboardAccess, PermissionCatalog.Names.CheckInManage];

    private static Workspace Make(WorkspaceKind kind) => new() { Id = Guid.NewGuid(), Name = "w", Kind = kind };

    /// <summary>A Personal workspace loses the gym permissions and keeps the starter ones.</summary>
    [Fact]
    public void Personal_workspace_grants_no_gym_permission()
        => Assert.Equal([PermissionCatalog.Names.UsersRead], GymPermissionRule.Apply(RolePermissions, Make(WorkspaceKind.Personal)));

    /// <summary>A gym keeps every permission of the role.</summary>
    [Fact]
    public void Managed_workspace_keeps_the_role_permissions()
        => Assert.Equal(RolePermissions, GymPermissionRule.Apply(RolePermissions, Make(WorkspaceKind.Managed)));

    /// <summary>The gym list holds every permission of the gym module (ids 12xx), so a new one cannot be forgotten.</summary>
    [Fact]
    public void Gym_list_matches_the_gym_permissions_of_the_catalog()
    {
        var gymModule = PermissionCatalog.All.Where(p => p.Id.ToString("N")[^4..].StartsWith("12")).Select(p => p.Name);

        Assert.Equal(gymModule.Order(), PermissionCatalog.Gym.Order());
    }

    /// <summary>Even the platform admin cannot use a gym-admin action in a Personal workspace.</summary>
    [Fact]
    public async Task Guard_refuses_a_personal_workspace_even_for_the_platform_admin()
    {
        var workspace = Make(WorkspaceKind.Personal);

        var result = await GymAdminGuard.CheckAsync(PlatformAdmin(workspace.Id), workspace, null!, default);

        Assert.Equal("Gym.NotAGym", result.Error.Code);
    }

    /// <summary>The platform admin passes in a gym.</summary>
    [Fact]
    public async Task Guard_accepts_the_platform_admin_in_a_gym()
    {
        var workspace = Make(WorkspaceKind.Managed);

        var result = await GymAdminGuard.CheckAsync(PlatformAdmin(workspace.Id), workspace, null!, default);

        Assert.True(result.IsSuccess);
    }

    private static CallerContext PlatformAdmin(Guid workspaceId) => new(
        Guid.NewGuid(), "a@test.local", IsPlatformAdmin: true, workspaceId, Guid.NewGuid(), RoleLevel: 1,
        new HashSet<string>(), SessionId: null, EmailVerified: true, MustChangeCredentials: false, MustChangePassword: false);
}
