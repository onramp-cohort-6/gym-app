using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.Shop.Contracts;

namespace Core.Application.Features.Shop.Commands.FulfilShopReservation;

/// <summary>
/// Staff hand a reservation over at the counter (<c>POST /shop/reservations/{id}/fulfil</c>, <c>shop.fulfil</c>): it becomes Collected
/// and the member is told. 404 <c>Shop.ReservationNotFound</c>, 409 <c>Shop.ReservationNotOpen</c> unless it is still Reserved.
/// </summary>
[RequiresFeature(FeatureRegistry.Keys.GymShop)]
public sealed record FulfilShopReservationCommand(Guid ReservationId) : ICommand<ReservationFulfilledDto>;
