namespace Core.Domain.Features;

/// <summary>
/// The one rule that combines the three levels. <c>null</c> means "no row, inherit".
/// A feature is available only when no level has explicitly turned it off.
/// </summary>
public static class FeatureResolver
{
    public static bool Resolve(bool? platform, bool? organisation, bool? membership) =>
        platform != false && organisation != false && membership != false;
}
