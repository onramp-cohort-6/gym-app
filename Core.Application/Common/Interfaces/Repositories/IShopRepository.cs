using Core.Application.Common.Paging;
using Core.Domain.Media;
using Core.Domain.Shop;

namespace Core.Application.Common.Interfaces.Repositories;

/// <summary>A product with its photo asset (null when it has none).</summary>
public sealed record ShopItemWithPhoto(ShopItem Item, MediaAsset? Photo);

/// <summary>Shop categories and products of the session gym. Subject to the tenancy filter: only the session gym is visible.</summary>
public interface IShopRepository
{
    /// <summary>Tracked category, or null (also for another gym's id).</summary>
    Task<ShopCategory?> GetCategoryAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>True when the gym has a category with this name (case-insensitive), other than <paramref name="exceptId"/>.</summary>
    Task<bool> CategoryNameExistsAsync(string name, Guid? exceptId, CancellationToken cancellationToken = default);

    /// <summary>Tracked product, or null (also for another gym's id).</summary>
    Task<ShopItem?> GetItemAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Categories in display order (sort order, then name); the switched-off ones only when <paramref name="includeInactive"/>.</summary>
    Task<List<ShopCategory>> ListCategoriesAsync(bool includeInactive, CancellationToken cancellationToken = default);

    /// <summary>
    /// One page of products ordered by category sort order, name and id, with the total count. A switched-off product is
    /// listed only when <paramref name="includeInactive"/>; <paramref name="categoryId"/> keeps one category.
    /// </summary>
    Task<(List<ShopItemWithPhoto> Rows, int TotalCount)> ListItemsAsync(
        Guid? categoryId, bool includeInactive, PageRequest page, CancellationToken cancellationToken = default);

    /// <summary>One product with its photo, read-only, or null (also for another gym's id).</summary>
    Task<ShopItemWithPhoto?> GetItemWithPhotoAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>The image of the session gym that can be saved on a product (uploaded, processing or ready), or null.</summary>
    Task<MediaAsset?> GetUsableImageAsync(Guid mediaAssetId, CancellationToken cancellationToken = default);

    void Add(ShopCategory category);

    void Add(ShopItem item);

    /// <summary>Saves; false when the unique category name was taken by a parallel request .</summary>
    Task<bool> TrySaveCategoryAsync(CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
