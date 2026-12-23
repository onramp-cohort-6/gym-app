using Core.Domain.Common;

namespace Core.Domain.Points;

/// <summary>A badge a member can earn. Global: the same eight badges in every gym (<see cref="PointsCatalog"/>).</summary>
public sealed class Badge : Entity
{
    /// <summary>Stable code, unique, for example <c>IronHabit</c>.</summary>
    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string IconKey { get; set; } = string.Empty;
}
