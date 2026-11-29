namespace Core.Application.Common.Policy;

/// <summary>
/// Put on a command/query class whose feature needs a capability. <c>CapabilityBehavior</c>
/// refuses the request with 403 <c>Feature.Disabled</c> while the capability is off. For
/// channel-specific requests implement <see cref="ICapabilityRequest"/> instead.
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
public sealed class RequiresCapabilityAttribute(Capability capability) : Attribute
{
    public Capability Capability { get; } = capability;
}
