using Core.Domain.Identity;

namespace Core.Application.Common.Interfaces.Repositories;

public interface IPasswordResetCodeRepository
{
    /// <summary>The user's newest reset code row (consumed or not), or null. Tracked.</summary>
    Task<PasswordResetCode?> GetLatestForUserAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>How many reset codes were issued to the user since <paramref name="since"/> (any state).</summary>
    Task<int> CountSinceAsync(Guid userId, DateTimeOffset since, CancellationToken cancellationToken = default);

    /// <summary>Marks every still-open code of the user consumed. Tracked; the caller saves.</summary>
    Task ConsumeOpenForUserAsync(Guid userId, CancellationToken cancellationToken = default);

    void Add(PasswordResetCode code);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
