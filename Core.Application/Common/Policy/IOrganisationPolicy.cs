namespace Core.Application.Common.Policy;

/// <summary>
/// The single way feature code asks "is this allowed / what is the value". Today it answers
/// from the platform level (<c>AppSettings</c> + the services registry); later layers sit
/// behind this same interface. Feature code must never read <c>AppSettings</c> or options.
/// </summary>
public interface IOrganisationPolicy
{
    Task<PolicySnapshot> GetSnapshotAsync(CancellationToken cancellationToken = default);

    Task<bool> IsEnabledAsync(Capability capability, CancellationToken cancellationToken = default);
}
