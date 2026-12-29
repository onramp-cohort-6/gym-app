using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Shop.Contracts;
using Core.Domain.Notifications;
using Core.Domain.Shop;

namespace Core.Application.Features.Shop.Commands.FulfilShopReservation;

public sealed class FulfilShopReservationCommandHandler(
    ICallerContextService callerContextService,
    IShopRepository shop,
    IGymNotifier notifier,
    IActivityLogService activityLogService,
    ILogger<FulfilShopReservationCommandHandler> logger) : IRequestHandler<FulfilShopReservationCommand, Result<ReservationFulfilledDto>>
{
    public async Task<Result<ReservationFulfilledDto>> Handle(FulfilShopReservationCommand command, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<ReservationFulfilledDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        // Another gym's id is not visible through the tenant filter, so it is a plain 404.
        var reservation = await shop.GetReservationAsync(command.ReservationId, cancellationToken);
        if (reservation is null)
            return Result<ReservationFulfilledDto>.Failure(Error.NotFound("Shop.ReservationNotFound", "Reservation not found."));

        var now = DateTimeOffset.UtcNow;
        // One conditional UPDATE decides: a fulfil racing a cancel, the expiry job or itself has exactly one winner.
        if (!await shop.TryFulfilReservationAsync(reservation.Id, caller.UserId, now, cancellationToken))
            return Result<ReservationFulfilledDto>.Failure(Error.Conflict("Shop.ReservationNotOpen", "This reservation is no longer open."));

        // The change is saved: nothing below may turn it into an error for staff.
        try
        {
            await activityLogService.LogAsync(caller.UserId, caller.WorkspaceId, "ShopReservation", reservation.Id, "Collected", cancellationToken: CancellationToken.None);
            var item = await shop.PeekItemAsync(reservation.ItemId, CancellationToken.None);
            await notifier.NotifyAsync(new GymNotification(
                caller.WorkspaceId, [reservation.UserId], NotificationType.Success, "Order collected",
                $"Your order R-{reservation.ReservationNumber:D4}{(item is null ? "" : $" ({item.Name})")} was handed over. Thank you!",
                "ShopReservation", reservation.Id), CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Reservation {ReservationId} was collected but the log or the member notice failed", reservation.Id);
        }

        return Result<ReservationFulfilledDto>.Success(new ReservationFulfilledDto(reservation.Id, ReservationStatus.Collected, now));
    }
}
