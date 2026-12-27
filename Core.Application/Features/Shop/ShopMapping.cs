using Core.Application.Features.Shop.Contracts;
using Core.Domain.Shop;

namespace Core.Application.Features.Shop;

/// <summary>Turns shop rows into the contract shapes. A product is in stock when stock is not tracked or units are left.</summary>
public static class ShopMapping
{
    public static bool IsInStock(ShopItem item) => !item.TrackStock || item.StockQuantity > 0;

    public static ShopItemRowDto ToRow(ShopItem item, string? photoUrl) => new(
        item.Id, item.CategoryId, item.Name, photoUrl, item.Price, item.PointsPrice, IsInStock(item), item.IsActive);

    /// <summary>
    /// The full product. The stored fields only <c>shop.manage</c> edits (photo id, stock count) are left out unless
    /// <paramref name="forManager"/>; the available quantity is what a member may see.
    /// </summary>
    public static ShopItemDto ToDto(ShopItem item, string? photoUrl, bool forManager = true) => new(
        item.Id, item.CategoryId, item.Name, photoUrl, item.Price, item.PointsPrice, IsInStock(item), item.IsActive, item.Description,
        AvailableQuantity: item.TrackStock ? item.StockQuantity : null,
        item.MaxPerReservation, item.ReservationValidHours, item.MemberMayCancel,
        forManager ? item.MediaAssetId : null, item.TrackStock, forManager ? item.StockQuantity : null);
}
