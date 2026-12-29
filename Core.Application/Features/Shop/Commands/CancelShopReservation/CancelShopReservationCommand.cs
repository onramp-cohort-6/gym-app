using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.Shop.Contracts;

namespace Core.Application.Features.Shop.Commands.CancelShopReservation;

/// <summary>
/// A member cancels their own reservation (<c>POST /shop/reservations/{id}/cancel</c>): the stock goes back and the points paid are
/// returned, in one transaction. 404 <c>Shop.ReservationNotFound</c> (also for someone else's reservation), 409 <c>Shop.CancelNotAllowed</c>
/// when the product does not let members cancel, 409 <c>Shop.ReservationNotOpen</c> once it is collected, cancelled or expired.
/// </summary>
[RequiresFeature(FeatureRegistry.Keys.GymShop)]
public sealed record CancelShopReservationCommand(Guid ReservationId) : ICommand<ReservationCancelledDto>;
