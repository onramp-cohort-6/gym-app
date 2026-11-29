namespace Core.Application.Common.Policy;

/// <summary>
/// Which delivery services are ACTIVE: the resolved sender delivers externally AND its
/// settings pass a cheap validity check. Never calls the external provider.
/// </summary>
public interface IServiceRegistry
{
    Task<bool> IsActiveAsync(ServiceKind service, CancellationToken cancellationToken = default);

    Task<IReadOnlySet<ServiceKind>> GetActiveAsync(CancellationToken cancellationToken = default);
}
