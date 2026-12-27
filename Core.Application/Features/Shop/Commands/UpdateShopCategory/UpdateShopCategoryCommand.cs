using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.Shop.Contracts;

namespace Core.Application.Features.Shop.Commands.UpdateShopCategory;

/// <summary>Renames, reorders or switches off a category (<c>PUT /shop/categories/{id}</c>); a category is never deleted. 404 <c>Shop.CategoryNotFound</c>, 409 <c>Shop.CategoryNameTaken</c>.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymShop)]
public sealed record UpdateShopCategoryCommand(Guid Id, string Name, int SortOrder, bool IsActive) : ICommand<ShopCategoryDto>;
