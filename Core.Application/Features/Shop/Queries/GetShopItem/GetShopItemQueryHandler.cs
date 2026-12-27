using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Shop.Contracts;
using Core.Domain.Identity;

namespace Core.Application.Features.Shop.Queries.GetShopItem;

public sealed class GetShopItemQueryHandler(
    ICallerContextService callerContextService,
    IShopRepository shop,
    IMediaUrlResolver mediaUrls) : IRequestHandler<GetShopItemQuery, Result<ShopItemDto>>
{
    public async Task<Result<ShopItemDto>> Handle(GetShopItemQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<ShopItemDto>.Failure(callerResult.Error);
        var manager = callerResult.Value!.PermissionNames.Contains(PermissionCatalog.Names.ShopManage);

        var row = await shop.GetItemWithPhotoAsync(request.Id, cancellationToken);
        if (row is null || (!row.Item.IsActive && !manager))
            return Result<ShopItemDto>.Failure(Error.NotFound("Shop.ItemNotFound", "Product not found."));

        var urls = await mediaUrls.GetReadyUrlsAsync(row.Photo is null ? [] : [row.Photo], cancellationToken);
        return Result<ShopItemDto>.Success(ShopMapping.ToDto(row.Item, row.Photo is not null && urls.TryGetValue(row.Photo.Id, out var url) ? url : null, manager));
    }
}
