using Core.Domain.Common;

namespace Core.Domain.Identity;

public sealed class SocialLink : AuditableEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public string Name { get; set; } = null!;
    public string Link { get; set; } = null!;
}
