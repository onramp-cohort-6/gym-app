using Core.Application.Common.Features;
using Core.Domain.Features;

namespace Core.Application.Features.FeatureSwitches;

/// <summary>
/// One feature at one level. <c>Enabled</c> is this level's own switch (no row = on).
/// <c>Available</c> says whether this level can currently change the feature: false when a higher
/// level already switched it off (a lower level can only turn a feature off, never on).
/// </summary>
public sealed record FeatureSwitchItem(string Key, string Title, string Group, bool Enabled, bool Available);

internal static class FeatureSwitchRules
{
    /// <summary>Keys the platform admin can never switch off, so the admin cannot lock themselves out.</summary>
    public static readonly IReadOnlySet<string> Protected = new HashSet<string> { FeatureRegistry.Keys.PlatformPage };

    public static bool IsOn(IEnumerable<FeatureSwitch> rows, string key, FeatureLevel level, Guid scopeId) =>
        rows.FirstOrDefault(r => r.Key == key && r.Level == level && r.ScopeId == scopeId)?.Enabled ?? true;

    public static List<FeatureSwitchItem> Build(IEnumerable<FeatureSwitch> own, Func<string, bool> available) =>
        FeatureRegistry.All
            .Select(f => new FeatureSwitchItem(
                f.Key,
                f.Title,
                f.Group,
                own.FirstOrDefault(r => r.Key == f.Key)?.Enabled ?? true,
                available(f.Key)))
            .ToList();
}
