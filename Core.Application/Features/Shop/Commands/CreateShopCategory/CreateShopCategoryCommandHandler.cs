using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Shop.Contracts;
using Core.Domain.Shop;

namespace Core.Application.Features.Shop.Commands.CreateShopCategory;

public sealed class CreateShopCategoryCommandHandler(
    ICallerContextService callerContextService,
    IShopRepository shop,
    IActivityLogService activityLogService) : IRequestHandler<CreateShopCategoryCommand, Result<ShopCategoryDto>>
{
    public async Task<Result<ShopCategoryDto>> Handle(CreateShopCategoryCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<ShopCategoryDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var name = request.Name.Trim();
        if (await shop.CategoryNameExistsAsync(name, null, cancellationToken))
            return Result<ShopCategoryDto>.Failure(NameTaken());

        var category = new ShopCategory { Id = Guid.NewGuid(), WorkspaceId = caller.WorkspaceId, Name = name, SortOrder = request.SortOrder };
        shop.Add(category);
        if (!await shop.TrySaveCategoryAsync(cancellationToken))
            return Result<ShopCategoryDto>.Failure(NameTaken());

        await activityLogService.LogAsync(caller.UserId, caller.WorkspaceId, "ShopCategory", category.Id, "Created", null, cancellationToken);
        return Result<ShopCategoryDto>.Success(new ShopCategoryDto(category.Id, category.Name, category.SortOrder, category.IsActive));
    }

    internal static Error NameTaken() => Error.Conflict("Shop.CategoryNameTaken", "A category with this name already exists.");
}
