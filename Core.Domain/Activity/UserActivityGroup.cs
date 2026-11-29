using Core.Domain.Common;

namespace Core.Domain.Activity;

public sealed class UserActivityGroup : Entity
{
    public Guid UserId { get; set; }
    public long Date { get; set; }
    public List<UserActivityEvent> Events { get; set; } = [];
}
