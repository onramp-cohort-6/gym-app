using Core.Domain.Common;

namespace Core.Domain.Identity;

public sealed class PhoneNumber : AuditableEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public string? Name { get; set; }
    public string? DialCode { get; set; }
    public string Number { get; set; } = null!;
}
