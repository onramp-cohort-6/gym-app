using Core.Domain.Common;

namespace Core.Domain.Gyms;

/// <summary>One amenity a gym picked (M1.21-C): a code of <see cref="DirectoryCatalog.Amenities"/>.</summary>
public sealed class GymAmenity : IGymScoped
{
    public const int CodeMaxLength = 50;

    public Guid WorkspaceId { get; set; }
    public string Code { get; set; } = null!;
}
