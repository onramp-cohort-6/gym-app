using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Paging;
using Core.Application.Features.Shop.Contracts;

namespace Core.Application.Features.Shop.Queries.GetShopItems;

/// <summary>
/// One offset page of products (<c>GET /shop/items</c>), by category, name and id; <see cref="CategoryId"/> keeps one category.
/// Any member sees the active products; <c>shop.manage</c> also sees the switched-off ones. A sold-out product is listed with
/// <c>isInStock: false</c>. The photo address is set only once the photo is ready.
/// </summary>
[RequiresFeature(FeatureRegistry.Keys.GymShop)]
public sealed record GetShopItemsQuery(Guid? CategoryId = null, int Page = 1, int PageSize = PageRequest.DefaultPageSize)
    : IQuery<PagedResponse<ShopItemRowDto>>;
