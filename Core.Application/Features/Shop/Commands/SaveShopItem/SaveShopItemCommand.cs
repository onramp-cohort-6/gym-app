using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.Shop.Contracts;

namespace Core.Application.Features.Shop.Commands.SaveShopItem;

/// <summary>
/// Creates a product (<c>POST /shop/items</c>, <see cref="Id"/> null) or replaces all its fields (<c>PUT /shop/items/{id}</c>); a product
/// is switched off with <c>IsActive</c>, never deleted (<c>shop.manage</c> checked on the route). 404 <c>Shop.ItemNotFound</c> (update),
/// 404 <c>Shop.CategoryNotFound</c>, 404 <c>Media.NotFound</c> (also for an image that is not uploaded yet or is not an image).
/// The stock count is kept only while <c>TrackStock</c> is on.
/// </summary>
[RequiresFeature(FeatureRegistry.Keys.GymShop)]
public sealed record SaveShopItemCommand(Guid? Id, SaveShopItemRequest Item) : ICommand<ShopItemDto>;
