namespace Core.Application.Common.Features;

/// <summary>
/// Put on a command/query class that belongs to a registry feature. <c>FeatureBehavior</c> refuses the
/// request with 403 <c>Feature.Disabled</c> while the feature is off for the caller (platform,
/// organisation or membership switch). Platform admins and support sessions are never refused, so the
/// platform can always be put right.
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
public sealed class RequiresFeatureAttribute(string key) : Attribute
{
    public string Key { get; } = key;
}
