using Core.Domain.Common;

namespace Core.Domain.Activity;

public sealed class UserActivityEvent : Entity
{
    public Guid GroupId { get; set; }
    public UserActivityGroup Group { get; set; } = null!;
    public string Type { get; set; } = null!;
    public long DateTime { get; set; }
    public string? Ticket { get; set; }
    public int Status { get; set; }
    public string? UserName { get; set; }
    public string? UserImg { get; set; }
    public string? Comment { get; set; }
    public string? Tags { get; set; }
    public string? Files { get; set; }
    public string? Assignee { get; set; }
}
