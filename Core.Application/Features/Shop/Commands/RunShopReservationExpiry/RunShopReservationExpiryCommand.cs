using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Shop.Commands.RunShopReservationExpiry;

/// <summary>
/// Body of the tracked <c>ShopReservationExpiry</c> job (every 5 minutes): every Reserved reservation whose valid time ran out becomes
/// Expired, and its stock and the points paid are put back. Returns how many were expired.
/// </summary>
public sealed record RunShopReservationExpiryCommand : ICommand<int>;
