using Microsoft.EntityFrameworkCore;
using Npgsql;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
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

    public Task<List<ShopCategory>> ListCategoriesAsync(bool includeInactive, CancellationToken cancellationToken = default) =>
        dbContext.ShopCategories.AsNoTracking()
            .Where(c => includeInactive || c.IsActive)
            .OrderBy(c => c.SortOrder).ThenBy(c => c.Name).ThenBy(c => c.Id)
            .ToListAsync(cancellationToken);

    public async Task<(List<ShopItemWithPhoto> Rows, int TotalCount)> ListItemsAsync(
        Guid? categoryId, bool includeInactive, PageRequest page, CancellationToken cancellationToken = default)
    {
        var query = dbContext.ShopItems.AsNoTracking()
            .Where(i => (includeInactive || i.IsActive) && (categoryId == null || i.CategoryId == categoryId));

        var total = await query.CountAsync(cancellationToken);
        var rows = await (
                from item in query
                join category in dbContext.ShopCategories on item.CategoryId equals category.Id
                join media in dbContext.MediaAssets on item.MediaAssetId equals media.Id into photos
                from photo in photos.DefaultIfEmpty()
                orderby category.SortOrder, category.Name, category.Id, item.Name, item.Id
                select new { item, photo })
            .Skip(page.Skip).Take(page.PageSize)
            .ToListAsync(cancellationToken);

        return (rows.Select(r => new ShopItemWithPhoto(r.item, r.photo)).ToList(), total);
    }

    public async Task<ShopItemWithPhoto?> GetItemWithPhotoAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var row = await (
                from item in dbContext.ShopItems.AsNoTracking()
                where item.Id == id
                join media in dbContext.MediaAssets on item.MediaAssetId equals media.Id into photos
                from photo in photos.DefaultIfEmpty()
                select new { item, photo })
            .FirstOrDefaultAsync(cancellationToken);
        return row is null ? null : new ShopItemWithPhoto(row.item, row.photo);
    }

    public Task<MediaAsset?> GetUsableImageAsync(Guid mediaAssetId, CancellationToken cancellationToken = default) =>
        dbContext.MediaAssets.AsNoTracking().FirstOrDefaultAsync(
            a => a.Id == mediaAssetId && a.Kind == MediaKind.Image && (a.Status == MediaStatus.Uploaded || a.Status == MediaStatus.Processing || a.Status == MediaStatus.Ready),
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
