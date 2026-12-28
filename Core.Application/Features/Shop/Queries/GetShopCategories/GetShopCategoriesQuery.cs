using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Paging;
using Core.Application.Features.Shop.Contracts;

namespace Core.Application.Features.Shop.Queries.GetShopCategories;

/// <summary>
/// Categories of the session gym in display order (<c>GET /shop/categories</c>). Any member sees the active ones with id and name;
/// <c>shop.manage</c> also gets sortOrder and isActive and the switched-off ones.
/// </summary>
[RequiresFeature(FeatureRegistry.Keys.GymShop)]
public sealed record GetShopCategoriesQuery : IQuery<ListResponse<ShopCategoryDto>>;
