using Core.Domain.Identity;

namespace Core.Application.Common.Interfaces.Repositories;

public interface IEmailVerificationTokenRepository
{
    Task<EmailVerificationToken?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default);

    /// <summary>The user's newest one-time code row (consumed or not), or null. Tracked.</summary>
    /// <summary>How many one-time codes were issued to the user since <paramref name="since"/> (any state).</summary>
    Task<int> CountCodesSinceAsync(Guid userId, DateTimeOffset since, CancellationToken cancellationToken = default);

    Task<EmailVerificationToken?> GetLatestCodeForUserAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Marks every still-open row of the user consumed (a fresh code is issued, or the email changed). Tracked; the caller saves.</summary>
    Task ConsumeOpenForUserAsync(Guid userId, CancellationToken cancellationToken = default);

    void Add(EmailVerificationToken token);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
