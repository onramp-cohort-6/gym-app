using Core.Application.Common.Paging;
using Core.Domain.Media;
using Core.Domain.Shop;

namespace Core.Application.Common.Interfaces.Repositories;

/// <summary>A product with its photo asset (null when it has none).</summary>
public sealed record ShopItemWithPhoto(ShopItem Item, MediaAsset? Photo);

/// <summary>A reservation with its product and the product's photo asset (null when it has none).</summary>
public sealed record ShopReservationWithItem(ShopReservation Reservation, ShopItem Item, MediaAsset? Photo);

/// <summary>A reservation for the counter queue: the product, its photo, and the names behind the member and the staff member who handled it (each null when unknown).</summary>
public sealed record StaffReservationRow(
    ShopReservation Reservation, ShopItem Item, MediaAsset? Photo,
    string? MemberFirstName, string? MemberLastName, string? MemberUsername,
    string? HandlerFirstName, string? HandlerLastName, string? HandlerUsername);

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

    /// <summary>
    /// One page of a member's own reservations, newest first (reserved time, then id). <paramref name="active"/> keeps the ones still
    /// to collect (Reserved); otherwise the finished ones (Collected, Cancelled, Expired). <paramref name="after"/> is the last row
    /// of the previous page; <paramref name="limit"/> rows are read (callers ask for one more than they show).
    /// </summary>
    Task<List<ShopReservationWithItem>> ListMyReservationsAsync(
        Guid userId, bool active, (DateTimeOffset ReservedAt, Guid Id)? after, int limit, CancellationToken cancellationToken = default);

    /// <summary>
    /// Moves a Reserved reservation to Cancelled with one conditional UPDATE and records who handled it. False when it is no
    /// longer Reserved (nothing changed), so a cancel racing a fulfil or the expiry job has exactly one winner.
    /// </summary>
    Task<bool> TryCancelReservationAsync(Guid id, Guid? handledByUserId, DateTimeOffset now, CancellationToken cancellationToken = default);

    /// <summary>
    /// One offset page of the gym's reservations for the counter, optionally one status. Open (Reserved) ones come first, oldest
    /// first, so the queue is worked in order; the rest follow, newest first.
    /// </summary>
    Task<(List<StaffReservationRow> Rows, int TotalCount)> ListStaffReservationsAsync(
        ShopReservationStatus? status, PageRequest page, CancellationToken cancellationToken = default);

    /// <summary>Moves a Reserved reservation to Collected with one conditional UPDATE. False when it is no longer Reserved (nothing changed).</summary>
    Task<bool> TryFulfilReservationAsync(Guid id, Guid handledByUserId, DateTimeOffset now, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reserved reservations whose valid time has passed, oldest first, read-only. Looks across gyms when the caller has opened a
    /// tenant bypass (the expiry job does).
    /// </summary>
    Task<List<ShopReservation>> ListDueReservationsAsync(DateTimeOffset now, int limit, CancellationToken cancellationToken = default);

    /// <summary>Moves a Reserved reservation to Expired with one conditional UPDATE. False when it is no longer Reserved (nothing changed).</summary>
    Task<bool> TryExpireReservationAsync(Guid id, DateTimeOffset now, CancellationToken cancellationToken = default);

    /// <summary>Puts <paramref name="quantity"/> units back with one UPDATE. A product that does not track stock is not changed.</summary>
    Task ReturnStockAsync(Guid itemId, int quantity, DateTimeOffset now, CancellationToken cancellationToken = default);

    void Add(ShopCategory category);

    void Add(ShopReservation reservation);

    void Add(ShopItem item);

    /// <summary>Saves; false when the unique category name was taken by a parallel request .</summary>
    Task<bool> TrySaveCategoryAsync(CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
