using Core.Domain.Identity;

namespace Core.Application.Common.Interfaces.Repositories;

public interface IPhoneVerificationCodeRepository
{
    /// <summary>The number's newest code row (consumed or not), or null. Tracked.</summary>
    Task<PhoneVerificationCode?> GetLatestForPhoneAsync(Guid phoneNumberId, CancellationToken cancellationToken = default);

    /// <summary>How many codes were issued to the user's numbers since <paramref name="since"/> (any state): the hourly send cap.</summary>
    Task<int> CountSinceAsync(Guid userId, DateTimeOffset since, CancellationToken cancellationToken = default);

    /// <summary>Marks every still-open code of the number consumed (a fresh code is issued, or the number changed). Tracked; the caller saves.</summary>
    Task ConsumeOpenForPhoneAsync(Guid phoneNumberId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Spends one guess on the code BEFORE it is compared, in a single conditional UPDATE (attempts + 1 while the code is
    /// open and under <paramref name="maxAttempts"/>; reaching the cap also burns it). False means no guess is left, so the
    /// caller refuses without comparing. Atomic on purpose: counting after the compare with a tracked
    /// <c>FailedAttempts++</c> loses updates, and parallel guesses then cost one attempt for the whole burst.
    /// </summary>
    Task<bool> TryReserveAttemptAsync(Guid codeId, int maxAttempts, CancellationToken cancellationToken = default);

    void Add(PhoneVerificationCode code);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
