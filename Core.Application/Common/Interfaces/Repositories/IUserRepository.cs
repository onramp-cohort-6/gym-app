using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Models;
using Core.Domain.Identity;

namespace Core.Application.Common.Interfaces.Repositories;

public interface IUserRepository
{
    Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<User?> GetByEmailWithRoleAsync(string email, CancellationToken cancellationToken = default);
    /// <summary>Active-or-not but non-deleted user by normalized username (see <c>UsernameRules.Normalize</c>), with Mfa/Notifications.</summary>
    Task<User?> GetByUsernameWithRoleAsync(string normalizedUsername, CancellationToken cancellationToken = default);

    /// <summary>
    /// Non-deleted user owning the CONFIRMED phone number with this E.164 value (<c>PhoneNumber.NormalizedNumber</c>, unique among
    /// confirmed numbers), with Mfa/Notifications. Sign-in by phone only; an unconfirmed number never matches.
    /// </summary>
    Task<User?> GetByConfirmedPhoneWithRoleAsync(string e164, CancellationToken cancellationToken = default);

    /// <summary>
    /// Clears the confirmation (flag, time and normalised value) of every phone number of the user in one UPDATE, so a deleted
    /// account stops holding the unique confirmed number. A restored user confirms the number again. Returns the rows changed.
    /// </summary>
    Task<int> ClearPhoneConfirmationsAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>True when a non-deleted user other than <paramref name="excludeUserId"/> already holds the (case-insensitive) username.</summary>
    Task<bool> IsUsernameTakenAsync(string username, Guid? excludeUserId = null, CancellationToken cancellationToken = default);

    /// <summary>Up to three deterministic free alternatives for a taken username, all verified in one query.</summary>
    Task<IReadOnlyList<string>> GetFreeUsernameSuggestionsAsync(string requestedUsername, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves, turning a hit on the unique username index (a lost race) into a 409
    /// <c>Username.Taken</c> failure carrying suggestions. Any other failure still throws.
    /// </summary>
    Task<Result> SaveChangesAsUsernameResultAsync(string? requestedUsername, CancellationToken cancellationToken = default);

    Task<User?> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default);
    /// <summary>Read-only user row for the per-request caller context: no tracking, no Includes (scalars only).</summary>
    Task<User?> GetIdentityAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<User?> GetByIdWithRoleAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<User?> GetByIdWithRoleAndProfileCollectionsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<List<User>> GetByIdsAsync(IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken = default);
    Task<List<string>> GetPermissionNamesByRoleIdAsync(Guid roleId, CancellationToken cancellationToken = default);
    Task<List<Guid>> GetAllActiveUserIdsAsync(CancellationToken cancellationToken = default);
    Task<List<Guid>> GetActiveUserIdsByIdsAsync(IReadOnlyList<Guid> userIds, CancellationToken cancellationToken = default);

    /// <summary>The first (oldest) phone number of each of the given users that has one; users without a number are absent.</summary>
    Task<List<UserPhoneContact>> GetFirstPhoneNumbersAsync(IReadOnlyList<Guid> userIds, CancellationToken cancellationToken = default);

    /// <summary>
    /// Counts active, non-deleted users carrying <see cref="User.IsPlatformAdmin"/>, excluding
    /// <paramref name="excludedUserId"/> — the "is anyone else left?" check behind the
    /// last-platform-admin guard.
    /// </summary>
    Task<int> CountOtherActivePlatformAdminsAsync(Guid excludedUserId, CancellationToken cancellationToken = default);

    /// <summary>MFA lock-out impact of removing <paramref name="channel"/> given the other channels that stay usable (S7).</summary>
    Task<MfaChannelImpact> GetMfaChannelImpactAsync(MfaChannel channel, IReadOnlyCollection<MfaChannel> otherUsableChannels, CancellationToken cancellationToken = default);
    void Add(User user);
    void Remove(User user);
    /// <summary>
    /// Counts one wrong password or wrong MFA code against the user with a single conditional UPDATE (not a tracked
    /// read-modify-write, which loses increments when guesses run in parallel), then locks the account for
    /// <c>User.LockDuration</c> once the counter reaches <c>User.MaxFailedLogins</c>. True when this call locked it.
    /// </summary>
    Task<bool> RegisterFailedLoginAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
