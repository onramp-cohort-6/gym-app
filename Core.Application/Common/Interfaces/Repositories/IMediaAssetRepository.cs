using Core.Domain.Media;

namespace Core.Application.Common.Interfaces.Repositories;

/// <summary>The stored result of processing. Thumbnail and duration are for videos only.</summary>
public sealed record CompletedMedia(
    string ObjectKey, string MimeType, long SizeBytes, int Width, int Height, string? ThumbnailKey = null, int? DurationSeconds = null);

public interface IMediaAssetRepository
{
    void Add(MediaAsset asset);

    /// <summary>Tracked asset of the session gym that belongs to this owner, or null (also for another gym or another owner).</summary>
    Task<MediaAsset?> GetOwnedAsync(Guid id, Guid ownerUserId, CancellationToken cancellationToken = default);

    /// <summary>
    /// One conditional update: an Uploaded asset, or a Processing one whose lease ran out, becomes Processing with one more
    /// attempt, leased until <paramref name="lockedUntil"/> (<paramref name="videoLockedUntil"/> for a video). Returns the claimed row, or null when it is not due or another worker has it.
    /// </summary>
    Task<MediaAsset?> TryClaimAsync(Guid id, DateTimeOffset now, DateTimeOffset lockedUntil, DateTimeOffset videoLockedUntil, CancellationToken cancellationToken = default);

    /// <summary>Ids that <see cref="TryClaimAsync"/> would accept now, oldest first.</summary>
    Task<List<Guid>> ListDueAsync(DateTimeOffset now, int take, CancellationToken cancellationToken = default);

    /// <summary>Ready, only while this attempt still owns the asset.</summary>
    Task<bool> TryCompleteAsync(Guid id, int attempt, CompletedMedia media, DateTimeOffset readyAt, CancellationToken cancellationToken = default);

    /// <summary>Failed, only while this attempt still owns the asset.</summary>
    Task<bool> TryFailAsync(Guid id, int attempt, string reason, CancellationToken cancellationToken = default);

    /// <summary>Back to Uploaded to be tried again after <paramref name="notBefore"/>.</summary>
    Task<bool> TryReleaseAsync(Guid id, int attempt, DateTimeOffset notBefore, CancellationToken cancellationToken = default);

    Task<List<MediaAsset>> ListStalePendingAsync(DateTimeOffset createdBefore, int take, CancellationToken cancellationToken = default);

    Task<bool> TryExpirePendingAsync(Guid id, string reason, CancellationToken cancellationToken = default);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
