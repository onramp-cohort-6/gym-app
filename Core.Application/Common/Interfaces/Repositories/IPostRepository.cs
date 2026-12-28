using Core.Domain.Social;

namespace Core.Application.Common.Interfaces.Repositories;

/// <summary>Writes of the social feed's posts in the session gym (the global tenancy filter applies).</summary>
public interface IPostRepository
{
    /// <summary>Whether a post of this gym, in any status, already uses the media asset.</summary>
    Task<bool> IsMediaUsedAsync(Guid mediaAssetId, CancellationToken cancellationToken = default);

    /// <summary>Saves the post; false when another post took its media asset first (unique index).</summary>
    Task<bool> TryAddAsync(Post post, CancellationToken cancellationToken = default);
}
