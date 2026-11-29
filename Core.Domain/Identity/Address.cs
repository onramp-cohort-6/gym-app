using Core.Domain.Common;

namespace Core.Domain.Identity;

public sealed class Address : Entity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public string? Label { get; set; }
    public string Street { get; set; } = null!;
    public string? Floor { get; set; }
    public string City { get; set; } = null!;
    public string PostalCode { get; set; } = null!;
    public string Country { get; set; } = null!;
}
