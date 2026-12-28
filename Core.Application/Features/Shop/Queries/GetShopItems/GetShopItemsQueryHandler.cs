using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Shop.Contracts;
using Core.Domain.Identity;

namespace Core.Application.Features.Shop.Queries.GetShopItems;

public sealed class GetShopItemsQueryHandler(
    ICallerContextService callerContextService,
    IShopRepository shop,
    IMediaUrlResolver mediaUrls) : IRequestHandler<GetShopItemsQuery, Result<PagedResponse<ShopItemRowDto>>>
{
    public async Task<Result<PagedResponse<ShopItemRowDto>>> Handle(GetShopItemsQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<PagedResponse<ShopItemRowDto>>.Failure(callerResult.Error);
        var manager = callerResult.Value!.PermissionNames.Contains(PermissionCatalog.Names.ShopManage);

        var page = PageRequest.From(request.Page, request.PageSize);
        var (rows, total) = await shop.ListItemsAsync(request.CategoryId, manager, page, cancellationToken);

        var urls = await mediaUrls.GetReadyUrlsAsync(rows.Where(r => r.Photo is not null).Select(r => r.Photo!), cancellationToken);
        var items = rows
            .Select(r => ShopMapping.ToRow(r.Item, r.Item.MediaAssetId is { } id && urls.TryGetValue(id, out var url) ? url : null))
            .ToList();
        return Result<PagedResponse<ShopItemRowDto>>.Success(PagedResponse<ShopItemRowDto>.Create(items, page, total));
    }
}
