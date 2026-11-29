using Core.Domain.Common;

namespace Core.Domain.Identity;

/// <summary>
/// One (organisation, role) pair a support user (<see cref="User.IsAssistant"/>) may enter in a
/// support session. Created and replaced only by the platform admin.
/// </summary>
public sealed class AssistantGrant : AuditableEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public Guid WorkspaceId { get; set; }
    public Workspace Workspace { get; set; } = null!;

    public Guid RoleId { get; set; }
    public Role Role { get; set; } = null!;
}
