using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Paging;
using Core.Application.Features.Shop.Contracts;

namespace Core.Application.Features.Shop.Queries.GetShopReservations;

/// <summary>
/// The gym's reservations for the counter (<c>GET /shop/reservations</c>, <c>shop.fulfil</c>), offset paged. Open ones come first,
/// oldest first; <see cref="Status"/> keeps one status.
/// </summary>
[RequiresFeature(FeatureRegistry.Keys.GymShop)]
public sealed record GetShopReservationsQuery(ReservationStatus? Status = null, int Page = 1, int PageSize = PageRequest.DefaultPageSize)
    : IQuery<PagedResponse<StaffReservationDto>>;
