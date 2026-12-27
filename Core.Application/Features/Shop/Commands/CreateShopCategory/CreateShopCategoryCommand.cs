using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.Shop.Contracts;

namespace Core.Application.Features.Shop.Commands.CreateShopCategory;

/// <summary>Adds a category to the session gym's shop (<c>POST /shop/categories</c>, <c>shop.manage</c> checked on the route). The name is unique within the gym (409 <c>Shop.CategoryNameTaken</c>).</summary>
[RequiresFeature(FeatureRegistry.Keys.GymShop)]
public sealed record CreateShopCategoryCommand(string Name, int SortOrder) : ICommand<ShopCategoryDto>;
