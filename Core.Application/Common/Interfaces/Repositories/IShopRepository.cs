using Core.Domain.Media;
using Core.Domain.Shop;

namespace Core.Application.Common.Interfaces.Repositories;

/// <summary>Shop categories and products of the session gym. Subject to the tenancy filter: only the session gym is visible.</summary>
public interface IShopRepository
{
    /// <summary>Tracked category, or null (also for another gym's id).</summary>
    Task<ShopCategory?> GetCategoryAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>True when the gym has a category with this name (case-insensitive), other than <paramref name="exceptId"/>.</summary>
    Task<bool> CategoryNameExistsAsync(string name, Guid? exceptId, CancellationToken cancellationToken = default);

    /// <summary>Tracked product, or null (also for another gym's id).</summary>
    Task<ShopItem?> GetItemAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>The image of the session gym that can be shown on a product (uploaded or ready), or null.</summary>
    Task<MediaAsset?> GetUsableImageAsync(Guid mediaAssetId, CancellationToken cancellationToken = default);

    void Add(ShopCategory category);

    void Add(ShopItem item);

    /// <summary>Saves; false when the unique category name was taken by a parallel request (the changes are then discarded).</summary>
    Task<bool> TrySaveCategoryAsync(CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
