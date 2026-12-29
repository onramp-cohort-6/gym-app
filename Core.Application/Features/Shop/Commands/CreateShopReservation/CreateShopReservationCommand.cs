using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.Shop.Contracts;

namespace Core.Application.Features.Shop.Commands.CreateShopReservation;

/// <summary>
/// A member reserves a product to collect at the counter (<c>POST /shop/reservations</c>): the stock goes down and, when paying with
/// points, the points are taken, all in one transaction, so a reservation never exists without its stock and points and the other way
/// round. 404 <c>Shop.ItemNotFound</c>, 422 <c>Shop.QuantityAboveMax</c>, 422 <c>Shop.PointsNotAccepted</c>, 409 <c>Shop.OutOfStock</c>,
/// 409 <c>Shop.InsufficientPoints</c>. Paying at the counter never touches the points ledger.
/// </summary>
[RequiresFeature(FeatureRegistry.Keys.GymShop)]
public sealed record CreateShopReservationCommand(CreateReservationRequest Request) : ICommand<ReservationCreatedDto>;
