namespace Core.Application.Common.Policy;

/// <summary>
/// For requests whose capability depends on the request itself (e.g. the MFA channel).
/// Return <c>null</c> when this particular request needs no capability (e.g. Totp).
/// A method, not a property, so it never reaches model binding or serialization.
/// </summary>
public interface ICapabilityRequest
{
    Capability? GetRequiredCapability();
}
