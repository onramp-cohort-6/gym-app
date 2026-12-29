using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Gyms.MyProfile;
using Core.Application.Features.Shop.Contracts;
using Core.Domain.Identity;
using Core.Domain.Notifications;
using Core.Domain.Shop;

namespace Core.Application.Features.Shop.Commands.CancelShopReservation;

public sealed class CancelShopReservationCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IShopRepository shop,
    IPointsLedger pointsLedger,
    IGymNotifier notifier,
    IActivityLogService activityLogService,
    ILogger<CancelShopReservationCommandHandler> logger) : IRequestHandler<CancelShopReservationCommand, Result<ReservationCancelledDto>>
{
    public async Task<Result<ReservationCancelledDto>> Handle(CancelShopReservationCommand command, CancellationToken cancellationToken)
    {
        var membership = await MyGymMembership.GetAsync(callerContextService, workspaceMembershipRepository, cancellationToken);
        if (!membership.IsSuccess)
            return Result<ReservationCancelledDto>.Failure(membership.Error);
        var gymId = membership.Value!.WorkspaceId;
        var userId = membership.Value.UserId;

        // Staff with shop.fulfil may cancel any reservation of the gym, whatever the product says; a member only their own.
        var staff = (await callerContextService.GetAsync(cancellationToken)).Value!.PermissionNames.Contains(PermissionCatalog.Names.ShopFulfil);

        // Someone else's reservation looks like a missing one for a member.
        var reservation = await shop.GetReservationAsync(command.ReservationId, cancellationToken);
        if (reservation is null || (!staff && reservation.UserId != userId))
            return Result<ReservationCancelledDto>.Failure(Error.NotFound("Shop.ReservationNotFound", "Reservation not found."));

        var item = await shop.PeekItemAsync(reservation.ItemId, cancellationToken);
        if (!staff && (item is null || !item.MemberMayCancel))
            return Result<ReservationCancelledDto>.Failure(Error.Conflict("Shop.CancelNotAllowed", "This reservation cannot be cancelled here. Ask the gym staff."));
        if (reservation.Status != ShopReservationStatus.Reserved)
            return NotOpen();

        var now = DateTimeOffset.UtcNow;
        var cancelled = await shop.RunInTransactionAsync(async () =>
        {
            // One conditional UPDATE decides: a cancel racing a fulfil, the expiry job or itself has exactly one winner.
            if (!await shop.TryCancelReservationAsync(reservation.Id, staff ? userId : null, now, cancellationToken))
                return Result<int>.Failure(NotOpen().Error);

            await shop.ReturnStockAsync(reservation.ItemId, reservation.Quantity, now, cancellationToken);
            if (reservation.PointsSpent > 0)
            {
                var refund = await pointsLedger.RefundAsync(new PointsRefundRequest(
                    gymId, reservation.UserId, reservation.PointsSpent, $"shop-cancel:{reservation.Id}", now,
                    SourceType: "ShopReservation", SourceId: reservation.Id), cancellationToken);
                if (!refund.IsSuccess)
                    return Result<int>.Failure(refund.Error);
            }

            // Read before the commit so nothing after it can fail the request.
            return Result<int>.Success((await pointsLedger.GetSummaryAsync(gymId, reservation.UserId, cancellationToken)).Balance);
        }, cancellationToken);
        if (!cancelled.IsSuccess)
            return Result<ReservationCancelledDto>.Failure(cancelled.Error);

        try
        {
            await activityLogService.LogAsync(userId, gymId, "ShopReservation", reservation.Id, staff ? "CancelledByStaff" : "Cancelled", cancellationToken: CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Activity log for cancelled shop reservation {ReservationId} failed after the commit", reservation.Id);
        }

        if (staff && reservation.UserId != userId)
        {
            try
            {
                await notifier.NotifyAsync(new GymNotification(
                    gymId, [reservation.UserId], NotificationType.Warning, "Order cancelled",
                    $"Your order R-{reservation.ReservationNumber:D4}{(item is null ? "" : $" ({item.Name})")} was cancelled by the gym."
                    + (reservation.PointsSpent > 0 ? $" {reservation.PointsSpent} points were returned." : ""),
                    "ShopReservation", reservation.Id), CancellationToken.None);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Reservation {ReservationId} was cancelled but the member could not be notified", reservation.Id);
            }
        }

        // The balance is the caller's own: only a member cancelling their own reservation gets it.
        return Result<ReservationCancelledDto>.Success(new ReservationCancelledDto(
            reservation.Id, ReservationStatus.Cancelled, reservation.PointsSpent, reservation.UserId == userId ? cancelled.Value : null));
    }

    private static Result<ReservationCancelledDto> NotOpen() =>
        Result<ReservationCancelledDto>.Failure(Error.Conflict("Shop.ReservationNotOpen", "This reservation is no longer open."));
}
