using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Shop.Commands.CreateShopCategory;
using Core.Application.Features.Shop.Contracts;

namespace Core.Application.Features.Shop.Commands.UpdateShopCategory;

public sealed class UpdateShopCategoryCommandHandler(
    ICallerContextService callerContextService,
    IShopRepository shop,
    IActivityLogService activityLogService) : IRequestHandler<UpdateShopCategoryCommand, Result<ShopCategoryDto>>
{
    public async Task<Result<ShopCategoryDto>> Handle(UpdateShopCategoryCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<ShopCategoryDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var category = await shop.GetCategoryAsync(request.Id, cancellationToken);
        if (category is null)
            return Result<ShopCategoryDto>.Failure(Error.NotFound("Shop.CategoryNotFound", "Category not found."));

        var name = request.Name.Trim();
        if (await shop.CategoryNameExistsAsync(name, category.Id, cancellationToken))
            return Result<ShopCategoryDto>.Failure(CreateShopCategoryCommandHandler.NameTaken());

        category.Name = name;
        category.SortOrder = request.SortOrder;
        category.IsActive = request.IsActive;
        if (!await shop.TrySaveCategoryAsync(cancellationToken))
            return Result<ShopCategoryDto>.Failure(CreateShopCategoryCommandHandler.NameTaken());

        await activityLogService.LogAsync(caller.UserId, caller.WorkspaceId, "ShopCategory", category.Id, "Updated", null, cancellationToken);
        return Result<ShopCategoryDto>.Success(new ShopCategoryDto(category.Id, category.Name, category.SortOrder, category.IsActive));
    }
}
