using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Shop.Contracts;
using Core.Domain.Shop;

namespace Core.Application.Features.Shop.Queries.GetShopReservations;

public sealed class GetShopReservationsQueryHandler(
    IShopRepository shop,
    IMediaUrlResolver mediaUrls) : IRequestHandler<GetShopReservationsQuery, Result<PagedResponse<StaffReservationDto>>>
{
    public async Task<Result<PagedResponse<StaffReservationDto>>> Handle(GetShopReservationsQuery query, CancellationToken cancellationToken)
    {
        var page = PageRequest.From(query.Page, query.PageSize);
        ShopReservationStatus? status = query.Status is { } s ? Enum.Parse<ShopReservationStatus>(s.ToString()) : null;
        var (rows, total) = await shop.ListStaffReservationsAsync(status, page, cancellationToken);

        var urls = await mediaUrls.GetReadyUrlsAsync(rows.Where(r => r.Photo is not null).Select(r => r.Photo!), cancellationToken);
        var items = rows
            .Select(r => ShopMapping.ToStaffReservation(r, r.Item.MediaAssetId is { } id && urls.TryGetValue(id, out var url) ? url : null))
            .ToList();
        return Result<PagedResponse<StaffReservationDto>>.Success(PagedResponse<StaffReservationDto>.Create(items, page, total));
    }
}
