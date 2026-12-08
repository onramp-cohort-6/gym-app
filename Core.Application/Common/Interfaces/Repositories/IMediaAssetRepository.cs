using Core.Domain.Media;

namespace Core.Application.Common.Interfaces.Repositories;

public interface IMediaAssetRepository
{
    void Add(MediaAsset asset);

    /// <summary>Tracked asset of the session gym that belongs to this owner, or null (also for another gym or another owner).</summary>
    Task<MediaAsset?> GetOwnedAsync(Guid id, Guid ownerUserId, CancellationToken cancellationToken = default);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
