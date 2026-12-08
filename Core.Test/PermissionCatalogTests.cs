using Core.Domain.Identity;
using Xunit;

namespace Core.Test;

/// <summary>
/// Stage B contract: the workspace-tree permission is retired. The catalog holds 16
/// entries, none under the "workspaces." namespace, and the retired GUID
/// 00000000-0000-0000-0000-000000000601 is never reused.
/// </summary>
public sealed class PermissionCatalogTests
{
    [Fact]
    public void Catalog_contains_no_workspaces_namespace_permission()
    {
        Assert.DoesNotContain(PermissionCatalog.All, p => p.Name.StartsWith("workspaces."));
    }

    [Fact]
    public void Catalog_does_not_reuse_the_retired_workspaces_permission_id()
    {
        Assert.DoesNotContain(
            PermissionCatalog.All,
            p => p.Id == Guid.Parse("00000000-0000-0000-0000-000000000601"));
    }

    [Fact]
    public void Catalog_holds_the_starter_permissions_and_the_gym_permissions()
    {
        Assert.Equal(26, PermissionCatalog.All.Count);   // 14 starter + 12 gym
    }
}
