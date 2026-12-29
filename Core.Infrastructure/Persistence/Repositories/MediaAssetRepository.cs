using Microsoft.EntityFrameworkCore;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Media;

namespace Core.Infrastructure.Persistence.Repositories;

/// <summary>Subject to the tenancy filter: only assets of the session gym are visible, and then only the ones this owner created.</summary>
public sealed class MediaAssetRepository(CoreDbContext dbContext) : IMediaAssetRepository
{
    public void Add(MediaAsset asset) => dbContext.MediaAssets.Add(asset);

    public Task<MediaAsset?> GetOwnedAsync(Guid id, Guid ownerUserId, CancellationToken cancellationToken = default) =>
        dbContext.MediaAssets.FirstOrDefaultAsync(a => a.Id == id && a.OwnerUserId == ownerUserId, cancellationToken);

    public async Task<MediaAsset?> TryClaimAsync(Guid id, DateTimeOffset now, DateTimeOffset lockedUntil, DateTimeOffset videoLockedUntil, CancellationToken cancellationToken = default)
    {
        var claimed = await Due(now).Where(a => a.Id == id).ExecuteUpdateAsync(s => s
            .SetProperty(a => a.Status, MediaStatus.Processing)
            .SetProperty(a => a.AttemptCount, a => a.AttemptCount + 1)
            .SetProperty(a => a.LockedUntil, a => a.Kind == MediaKind.Video ? videoLockedUntil : lockedUntil), cancellationToken);
        return claimed == 0 ? null : await dbContext.MediaAssets.AsNoTracking().SingleAsync(a => a.Id == id, cancellationToken);
    }

    public Task<List<Guid>> ListDueAsync(DateTimeOffset now, int take, CancellationToken cancellationToken = default) =>
        Due(now).OrderBy(a => a.CreatedAt).Select(a => a.Id).Take(take).ToListAsync(cancellationToken);

    public async Task<bool> TryCompleteAsync(Guid id, int attempt, CompletedMedia media, DateTimeOffset readyAt, CancellationToken cancellationToken = default) =>
        await Owned(id, attempt).ExecuteUpdateAsync(s => s
            .SetProperty(a => a.Status, MediaStatus.Ready)
            .SetProperty(a => a.ObjectKey, media.ObjectKey)
            .SetProperty(a => a.ThumbnailKey, media.ThumbnailKey)
            .SetProperty(a => a.MimeType, media.MimeType)
            .SetProperty(a => a.SizeBytes, media.SizeBytes)
            .SetProperty(a => a.Width, media.Width)
            .SetProperty(a => a.Height, media.Height)
            .SetProperty(a => a.DurationSeconds, media.DurationSeconds)
            .SetProperty(a => a.ReadyAt, readyAt)
            .SetProperty(a => a.LockedUntil, (DateTimeOffset?)null), cancellationToken) == 1;

    public async Task<bool> TryFailAsync(Guid id, int attempt, string reason, CancellationToken cancellationToken = default) =>
        await Owned(id, attempt).ExecuteUpdateAsync(s => s
            .SetProperty(a => a.Status, MediaStatus.Failed)
            .SetProperty(a => a.FailureReason, reason)
            .SetProperty(a => a.LockedUntil, (DateTimeOffset?)null), cancellationToken) == 1;

    public async Task<bool> TryReleaseAsync(Guid id, int attempt, DateTimeOffset notBefore, CancellationToken cancellationToken = default) =>
        await Owned(id, attempt).ExecuteUpdateAsync(s => s
            .SetProperty(a => a.Status, MediaStatus.Uploaded)
            .SetProperty(a => a.LockedUntil, notBefore), cancellationToken) == 1;

    public Task<List<MediaAsset>> ListStalePendingAsync(DateTimeOffset createdBefore, int take, CancellationToken cancellationToken = default) =>
        dbContext.MediaAssets.AsNoTracking()
            .Where(a => a.Status == MediaStatus.Pending && a.CreatedAt < createdBefore)
            .OrderBy(a => a.CreatedAt).Take(take).ToListAsync(cancellationToken);

    public async Task<bool> TryExpirePendingAsync(Guid id, string reason, CancellationToken cancellationToken = default) =>
        await dbContext.MediaAssets.Where(a => a.Id == id && a.Status == MediaStatus.Pending).ExecuteUpdateAsync(s => s
            .SetProperty(a => a.Status, MediaStatus.Failed)
            .SetProperty(a => a.FailureReason, reason), cancellationToken) == 1;

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => dbContext.SaveChangesAsync(cancellationToken);

    private IQueryable<MediaAsset> Due(DateTimeOffset now) => dbContext.MediaAssets.Where(a =>
        (a.Status == MediaStatus.Uploaded && (a.LockedUntil == null || a.LockedUntil <= now))
        || (a.Status == MediaStatus.Processing && a.LockedUntil <= now));

    private IQueryable<MediaAsset> Owned(Guid id, int attempt) =>
        dbContext.MediaAssets.Where(a => a.Id == id && a.Status == MediaStatus.Processing && a.AttemptCount == attempt);
}
