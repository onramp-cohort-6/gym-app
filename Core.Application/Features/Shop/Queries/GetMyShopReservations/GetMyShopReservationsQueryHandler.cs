using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Gyms.MyProfile;
using Core.Application.Features.Shop.Contracts;
using Core.Domain.Shop;

namespace Core.Application.Features.Shop.Queries.GetMyShopReservations;

public sealed class GetMyShopReservationsQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IShopRepository shop,
    IMediaUrlResolver mediaUrls) : IRequestHandler<GetMyShopReservationsQuery, Result<CursorPage<MyReservationDto>>>
{
    public async Task<Result<CursorPage<MyReservationDto>>> Handle(GetMyShopReservationsQuery query, CancellationToken cancellationToken)
    {
        var membership = await MyGymMembership.GetAsync(callerContextService, workspaceMembershipRepository, cancellationToken);
        if (!membership.IsSuccess)
            return Result<CursorPage<MyReservationDto>>.Failure(membership.Error);

        (DateTimeOffset, Guid)? after = null;
        if (!string.IsNullOrEmpty(query.Cursor) && CursorCodec.TryDecode(query.Cursor, out var reservedAt, out var id))
            after = (reservedAt, id);

        var take = CursorPage<MyReservationDto>.ClampTake(query.Take);
        // One extra row tells whether another page follows.
        var rows = await shop.ListMyReservationsAsync(membership.Value!.UserId, query.View == ReservationView.Active, after, take + 1, cancellationToken);

        var page = rows.Take(take).ToList();
        var urls = await mediaUrls.GetReadyUrlsAsync(page.Where(r => r.Photo is not null).Select(r => r.Photo!), cancellationToken);
        var items = page.Select(r => ShopMapping.ToMyReservation(
            r.Reservation, r.Item, r.Item.MediaAssetId is { } photoId && urls.TryGetValue(photoId, out var url) ? url : null)).ToList();
        var next = rows.Count > take ? CursorCodec.Encode(page[^1].Reservation.ReservedAt, page[^1].Reservation.Id) : null;
        return Result<CursorPage<MyReservationDto>>.Success(new CursorPage<MyReservationDto>(items, next));
    }
}
