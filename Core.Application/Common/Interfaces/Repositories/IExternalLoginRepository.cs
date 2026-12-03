using Core.Domain.Identity;

namespace Core.Application.Common.Interfaces.Repositories;

public interface IExternalLoginRepository
{
    /// <summary>The link for a provider identity (tracked), or <c>null</c>.</summary>
    Task<ExternalLogin?> GetByProviderSubjectAsync(string provider, string subject, CancellationToken cancellationToken = default);

    /// <summary>The user's link to <paramref name="provider"/> (tracked), or <c>null</c>.</summary>
    Task<ExternalLogin?> GetByUserAndProviderAsync(Guid userId, string provider, CancellationToken cancellationToken = default);

    Task<List<ExternalLogin>> ListByUserAsync(Guid userId, CancellationToken cancellationToken = default);

    void Add(ExternalLogin login);

    void Remove(ExternalLogin login);

    /// <summary>
    /// Saves, turning a hit on either unique index (provider identity already linked, or the user already has
    /// the provider linked; a lost race) into a 409 <c>ExternalLogin.AlreadyLinked</c>. Any other failure throws.
    /// </summary>
    Task<Result> SaveChangesAsLinkResultAsync(CancellationToken cancellationToken = default);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
