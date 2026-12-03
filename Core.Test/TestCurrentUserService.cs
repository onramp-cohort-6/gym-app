using Core.Application.Common.Interfaces;

namespace Core.Test;

internal sealed class TestCurrentUserService : ICurrentUserService
{
    public Guid? UserId { get; set; }
    public string? Email { get; set; }
    public Guid? SessionId { get; set; }
    public Guid? WorkspaceId { get; set; }
    public bool IsSupportSession { get; set; }
    public Guid? ActingRoleId { get; set; }
    public Guid? ApiKeyId { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
}
