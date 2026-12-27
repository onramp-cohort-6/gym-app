using Microsoft.EntityFrameworkCore;
using Npgsql;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Media;
using Core.Domain.Shop;

namespace Core.Infrastructure.Persistence.Repositories;

/// <summary>Subject to the tenancy filter: only rows of the session gym are visible.</summary>
public sealed class ShopRepository(CoreDbContext dbContext) : IShopRepository
{
    public Task<ShopCategory?> GetCategoryAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.ShopCategories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public Task<bool> CategoryNameExistsAsync(string name, Guid? exceptId, CancellationToken cancellationToken = default)
    {
        var lowered = name.ToLower();
        return dbContext.ShopCategories.AnyAsync(c => c.Name.ToLower() == lowered && (exceptId == null || c.Id != exceptId), cancellationToken);
    }

    public Task<ShopItem?> GetItemAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.ShopItems.FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

    public Task<MediaAsset?> GetUsableImageAsync(Guid mediaAssetId, CancellationToken cancellationToken = default) =>
        dbContext.MediaAssets.AsNoTracking().FirstOrDefaultAsync(
            a => a.Id == mediaAssetId && a.Kind == MediaKind.Image && (a.Status == MediaStatus.Uploaded || a.Status == MediaStatus.Ready),
            cancellationToken);

    public void Add(ShopCategory category) => dbContext.ShopCategories.Add(category);

    public void Add(ShopItem item) => dbContext.ShopItems.Add(item);

    public async Task<bool> TrySaveCategoryAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return false;
        }
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => dbContext.SaveChangesAsync(cancellationToken);
}
