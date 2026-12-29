using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Paging;
using Core.Application.Features.Shop.Contracts;

namespace Core.Application.Features.Shop.Queries.GetMyShopReservations;

/// <summary>
/// The caller's own shop reservations (<c>GET /me/shop-reservations</c>), cursor paged, newest first. <see cref="View"/> Active is
/// what is still to collect, History is collected, cancelled and expired ones.
/// </summary>
[RequiresFeature(FeatureRegistry.Keys.GymShop)]
public sealed record GetMyShopReservationsQuery(ReservationView View = ReservationView.Active, string? Cursor = null, int? Take = null)
    : IQuery<CursorPage<MyReservationDto>>;
