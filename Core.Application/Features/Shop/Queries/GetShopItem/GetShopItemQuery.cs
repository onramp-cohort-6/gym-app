using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.Shop.Contracts;

namespace Core.Application.Features.Shop.Queries.GetShopItem;

/// <summary>
/// One product of the session gym (<c>GET /shop/items/{id}</c>). Any member; a switched-off product only for <c>shop.manage</c>
/// (404 <c>Shop.ItemNotFound</c> otherwise, also for another gym's id).
/// </summary>
[RequiresFeature(FeatureRegistry.Keys.GymShop)]
public sealed record GetShopItemQuery(Guid Id) : IQuery<ShopItemDto>;
