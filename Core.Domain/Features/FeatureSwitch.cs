using Core.Domain.Common;

namespace Core.Domain.Features;

/// <summary>
/// One explicit on/off row for a feature key at one level. No row means "inherit", which counts as on.
/// </summary>
public sealed class FeatureSwitch : Entity
{
    /// <summary>Feature key from <c>Core.Application.Common.Features.FeatureRegistry</c>, e.g. <c>signUp</c>.</summary>
    public string Key { get; set; } = null!;

    public FeatureLevel Level { get; set; }

    /// <summary>Guid.Empty for Platform, the workspace id for Organisation, the membership id for Membership.</summary>
    public Guid ScopeId { get; set; }

    public bool Enabled { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
