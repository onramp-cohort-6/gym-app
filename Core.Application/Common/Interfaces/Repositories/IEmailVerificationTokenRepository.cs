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

    /// <summary>
    /// Spends one guess on the code BEFORE it is compared, in a single conditional UPDATE (attempts + 1 while the code is
    /// open and under <paramref name="maxAttempts"/>; reaching the cap also burns it). False means no guess is left, so the
    /// caller refuses without comparing. Atomic on purpose: counting after the compare with a tracked
    /// <c>FailedAttempts++</c> loses updates, and parallel guesses then cost one attempt for the whole burst.
    /// </summary>
    Task<bool> TryReserveAttemptAsync(Guid codeId, int maxAttempts, CancellationToken cancellationToken = default);

    void Add(EmailVerificationToken token);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
