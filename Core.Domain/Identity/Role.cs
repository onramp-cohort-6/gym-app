using Core.Domain.Common;

namespace Core.Domain.Identity;

public sealed class Role : AuditableEntity
{
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public int Level { get; set; }
    public Guid? WorkspaceId { get; set; }

    public Workspace? Workspace { get; set; }
    public List<RolePermission> RolePermissions { get; set; } = [];
}
