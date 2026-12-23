namespace Core.Domain.Points;

/// <summary>A member level, reached by lifetime points. Global: the same six levels in every gym (<see cref="PointsCatalog"/>).</summary>
public sealed class Level
{
    /// <summary>Primary key: 1 is the lowest level.</summary>
    public int LevelNumber { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>Lifetime points needed to reach this level.</summary>
    public int MinLifetimePoints { get; set; }
}
