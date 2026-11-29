using Core.Domain.Common;

namespace Core.Domain.Audit;

public sealed class ActivityLog : Entity
{
    public Guid? UserId { get; set; }
    public Guid? WorkspaceId { get; set; }

    public string EntityType { get; set; } = null!;
    public Guid EntityId { get; set; }
    public string Action { get; set; } = null!;

    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public string? Metadata { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
