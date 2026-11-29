using Core.Domain.Common;

namespace Core.Domain.Identity;

public sealed class Permission : AuditableEntity
{
    public string Name { get; set; } = null!;
    public string? Description { get; set; }

    public List<RolePermission> RolePermissions { get; set; } = [];
}
