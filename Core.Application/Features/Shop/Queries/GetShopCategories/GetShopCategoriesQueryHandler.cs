using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Shop.Contracts;
using Core.Domain.Identity;

namespace Core.Application.Features.Shop.Queries.GetShopCategories;

public sealed class GetShopCategoriesQueryHandler(
    ICallerContextService callerContextService,
    IShopRepository shop) : IRequestHandler<GetShopCategoriesQuery, Result<ListResponse<ShopCategoryDto>>>
{
    public async Task<Result<ListResponse<ShopCategoryDto>>> Handle(GetShopCategoriesQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<ListResponse<ShopCategoryDto>>.Failure(callerResult.Error);
        var manager = callerResult.Value!.PermissionNames.Contains(PermissionCatalog.Names.ShopManage);

        var categories = await shop.ListCategoriesAsync(manager, cancellationToken);
        var items = categories
            .Select(c => manager ? new ShopCategoryDto(c.Id, c.Name, c.SortOrder, c.IsActive) : new ShopCategoryDto(c.Id, c.Name, null, null))
            .ToList();
        return Result<ListResponse<ShopCategoryDto>>.Success(new ListResponse<ShopCategoryDto>(items));
    }
}
