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
    /// open and under <paramref name="maxAttempts"/>). False means no guess is left, so the
    /// caller refuses without comparing. Atomic on purpose: counting after the compare with a tracked
    /// <c>FailedAttempts++</c> loses updates, and parallel guesses then cost one attempt for the whole burst.
    /// </summary>
    Task<bool> TryReserveAttemptAsync(Guid codeId, int maxAttempts, CancellationToken cancellationToken = default);

    /// <summary>
    /// Spends the code in one conditional UPDATE (<c>ConsumedAt</c> set only while it is still null) and says whether THIS
    /// call spent it. Call it after a correct guess and act only on true: two parallel submissions of the right code both
    /// compare equal, but exactly one of them wins here, so a one-time code can never be redeemed twice.
    /// </summary>
    Task<bool> TryConsumeAsync(Guid codeId, CancellationToken cancellationToken = default);

    /// <summary>After a WRONG guess: burns the code once its guesses are used up (<c>FailedAttempts</c> at or over the cap).</summary>
    Task BurnIfExhaustedAsync(Guid codeId, int maxAttempts, CancellationToken cancellationToken = default);

    /// <summary>True when ANOTHER number row (any account) is already confirmed with this E.164 value. Read-only.</summary>
    Task<bool> IsConfirmedElsewhereAsync(string e164, Guid exceptPhoneNumberId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves a confirmation. False means the partial unique index on confirmed numbers rejected it (a concurrent confirmation of the
    /// same number by another account won); the caller answers 409. Any other failure still throws.
    /// </summary>
    Task<bool> TrySaveConfirmationAsync(CancellationToken cancellationToken = default);

    void Add(PhoneVerificationCode code);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
