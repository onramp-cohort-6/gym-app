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

    /// <summary>A product, read-only (never tracked, so a later stock update is not hidden by a stale copy), or null (also for another gym's id).</summary>
    Task<ShopItem?> PeekItemAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Runs <paramref name="work"/> in one database transaction: it is committed only when the work returns a success, otherwise
    /// everything it wrote (stock, points, the reservation) is undone. Services called inside, such as the points ledger, join it.
    /// </summary>
    Task<Result<T>> RunInTransactionAsync<T>(Func<Task<Result<T>>> work, CancellationToken cancellationToken = default);

    /// <summary>
    /// Takes <paramref name="quantity"/> units with one conditional UPDATE, so parallel reservations can never take more than is left.
    /// A product that does not track stock always succeeds and is not changed. False when too few units are left (nothing changed).
    /// </summary>
    Task<bool> TryTakeStockAsync(Guid itemId, int quantity, DateTimeOffset now, CancellationToken cancellationToken = default);

    /// <summary>The gym's next reservation number, taken with one atomic UPDATE (the row stays locked until the transaction ends). Null when the gym has no settings row.</summary>
    Task<int?> TakeNextReservationNumberAsync(Guid workspaceId, CancellationToken cancellationToken = default);

    /// <summary>A reservation by id (read-only), or null. Used to recognise a transaction that committed but whose reply was lost, so a retry does not take stock twice.</summary>
    Task<ShopReservation?> GetReservationAsync(Guid id, CancellationToken cancellationToken = default);

    void Add(ShopCategory category);

    void Add(ShopReservation reservation);

    void Add(ShopItem item);

    /// <summary>Saves; false when the unique category name was taken by a parallel request .</summary>
    Task<bool> TrySaveCategoryAsync(CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
