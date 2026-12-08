using Microsoft.EntityFrameworkCore;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Media;

namespace Core.Infrastructure.Persistence.Repositories;

/// <summary>Subject to the tenancy filter: only assets of the session gym are visible, and then only the ones this owner created.</summary>
public sealed class MediaAssetRepository(CoreDbContext dbContext) : IMediaAssetRepository
{
    public void Add(MediaAsset asset) => dbContext.MediaAssets.Add(asset);

    public Task<MediaAsset?> GetOwnedAsync(Guid id, Guid ownerUserId, CancellationToken cancellationToken = default) =>
        dbContext.MediaAssets.FirstOrDefaultAsync(a => a.Id == id && a.OwnerUserId == ownerUserId, cancellationToken);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => dbContext.SaveChangesAsync(cancellationToken);
}
