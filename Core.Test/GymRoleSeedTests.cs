using Microsoft.EntityFrameworkCore;
using Core.Application.Common.Features;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>The gym permissions, default roles and feature keys that the migration seeds.</summary>
[Collection("Integration")]
public sealed class GymRoleSeedTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private async Task<HashSet<Guid>> RoleIdsWith(Guid permissionId)
    {
        await using var db = SeedDb();
        return (await db.RolePermissions.Where(rp => rp.PermissionId == permissionId).Select(rp => rp.RoleId).ToListAsync()).ToHashSet();
    }

    /// <summary>Only Manager and Admin hold points.adjust (staff points).</summary>
    [Fact]
    public async Task Only_manager_and_admin_can_adjust_points()
    {
        var holders = await RoleIdsWith(PermissionCatalog.Ids.PointsAdjust);

        Assert.Equal([AdminRoleId, GymRoles.ManagerId], holders.OrderBy(g => g).ToList());
    }

    /// <summary>
    /// dashboard.access (the staff web dashboard) is held by Admin, Manager, Coach and Front desk only: never Member and
    /// never the starter's User role.
    /// </summary>
    [Fact]
    public async Task Dashboard_access_is_held_by_staff_roles_only()
    {
        var holders = await RoleIdsWith(PermissionCatalog.Ids.DashboardAccess);

        Assert.Equal(
            new[] { AdminRoleId, GymRoles.ManagerId, GymRoles.CoachId, GymRoles.FrontDeskId }.OrderBy(g => g).ToList(),
            holders.OrderBy(g => g).ToList());
        Assert.DoesNotContain(GymRoles.MemberId, holders);
        Assert.DoesNotContain(Guid.Parse("00000000-0000-0000-0000-000000000002"), holders);
    }

    /// <summary>
    /// knowledge.manage (what the assistant knows and says) is held by Admin and Manager only: not Coach, Front desk,
    /// Member or the starter's User role.
    /// </summary>
    [Fact]
    public async Task Only_manager_and_admin_can_manage_knowledge()
    {
        var holders = await RoleIdsWith(PermissionCatalog.Ids.KnowledgeManage);

        Assert.Equal([AdminRoleId, GymRoles.ManagerId], holders.OrderBy(g => g).ToList());
    }

    /// <summary>The seeded Admin never gets users.force-add, and every new gym permission is in the database.</summary>
    [Fact]
    public async Task Admin_has_no_force_add_and_all_gym_permissions_are_seeded()
    {
        Assert.DoesNotContain(AdminRoleId, await RoleIdsWith(PermissionCatalog.Ids.UsersForceAdd));
        Assert.DoesNotContain(GymRoles.ManagerId, await RoleIdsWith(PermissionCatalog.Ids.UsersForceAdd));

        await using var db = SeedDb();
        var seeded = (await db.Permissions.Select(p => p.Id).ToListAsync()).ToHashSet();
        Assert.All(PermissionCatalog.All, p => Assert.Contains(p.Id, seeded));
    }

    /// <summary>No seeded role holds roles.manage: only the platform admin (who holds every catalog permission) has it.</summary>
    [Fact]
    public async Task No_seeded_role_holds_roles_manage()
    {
        Assert.Empty(await RoleIdsWith(PermissionCatalog.Ids.RolesManage));
    }

    /// <summary>The four default roles exist as global templates with their stable ids and levels, and Member is the lowest.</summary>
    [Fact]
    public async Task Default_gym_roles_are_seeded_with_stable_ids()
    {
        await using var db = SeedDb();
        var roles = await db.Roles.Where(r => r.WorkspaceId == null).ToDictionaryAsync(r => r.Id);

        foreach (var seed in GymRoles.All)
        {
            Assert.True(roles.TryGetValue(seed.Id, out var role), $"{seed.Name} is missing");
            Assert.Equal(seed.Name, role!.Name);
            Assert.Equal(seed.Level, role.Level);
        }

        Assert.True(GymRoles.All.Single(r => r.Id == GymRoles.MemberId).Level > GymRoles.All.Where(r => r.Id != GymRoles.MemberId).Max(r => r.Level));
    }

    /// <summary>Feature keys are unique and the gym keys are registered.</summary>
    [Fact]
    public void Gym_feature_keys_are_registered_and_unique()
    {
        var keys = FeatureRegistry.All.Select(f => f.Key).ToList();
        Assert.Equal(keys.Count, keys.Distinct().Count());
        Assert.True(FeatureRegistry.IsKnown(FeatureRegistry.Keys.GymCheckIn));
        Assert.True(FeatureRegistry.IsKnown(FeatureRegistry.Keys.GymAiCoach));
        Assert.True(FeatureRegistry.IsKnown(FeatureRegistry.Keys.GymMemberships));
        Assert.Equal(14, FeatureRegistry.All.Count(f => f.Group.StartsWith("Gym", StringComparison.Ordinal)));
    }
}
