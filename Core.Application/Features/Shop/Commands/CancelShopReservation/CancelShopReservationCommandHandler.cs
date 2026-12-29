using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Gyms.MyProfile;
using Core.Application.Features.Shop.Contracts;
using Core.Domain.Shop;

namespace Core.Application.Features.Shop.Commands.CancelShopReservation;

public sealed class CancelShopReservationCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IShopRepository shop,
    IPointsLedger pointsLedger,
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

        // Someone else's reservation looks like a missing one.
        var reservation = await shop.GetReservationAsync(command.ReservationId, cancellationToken);
        if (reservation is null || reservation.UserId != userId)
            return Result<ReservationCancelledDto>.Failure(Error.NotFound("Shop.ReservationNotFound", "Reservation not found."));

        var item = await shop.PeekItemAsync(reservation.ItemId, cancellationToken);
        if (item is null || !item.MemberMayCancel)
            return Result<ReservationCancelledDto>.Failure(Error.Conflict("Shop.CancelNotAllowed", "This reservation cannot be cancelled here. Ask the gym staff."));
        if (reservation.Status != ShopReservationStatus.Reserved)
            return NotOpen();

        var now = DateTimeOffset.UtcNow;
        var cancelled = await shop.RunInTransactionAsync(async () =>
        {
            // One conditional UPDATE decides: a cancel racing a fulfil, the expiry job or itself has exactly one winner.
            if (!await shop.TryCancelReservationAsync(reservation.Id, null, now, cancellationToken))
                return Result<int>.Failure(NotOpen().Error);

            await shop.ReturnStockAsync(reservation.ItemId, reservation.Quantity, now, cancellationToken);
            if (reservation.PointsSpent > 0)
            {
                var refund = await pointsLedger.RefundAsync(new PointsRefundRequest(
                    gymId, userId, reservation.PointsSpent, $"shop-cancel:{reservation.Id}", now,
                    SourceType: "ShopReservation", SourceId: reservation.Id), cancellationToken);
                if (!refund.IsSuccess)
                    return Result<int>.Failure(refund.Error);
            }

            // Read before the commit so nothing after it can fail the request.
            return Result<int>.Success((await pointsLedger.GetSummaryAsync(gymId, userId, cancellationToken)).Balance);
        }, cancellationToken);
        if (!cancelled.IsSuccess)
            return Result<ReservationCancelledDto>.Failure(cancelled.Error);

        try
        {
            await activityLogService.LogAsync(userId, gymId, "ShopReservation", reservation.Id, "Cancelled", cancellationToken: CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Activity log for cancelled shop reservation {ReservationId} failed after the commit", reservation.Id);
        }

        return Result<ReservationCancelledDto>.Success(new ReservationCancelledDto(
            reservation.Id, ReservationStatus.Cancelled, reservation.PointsSpent, cancelled.Value));
    }

    private static Result<ReservationCancelledDto> NotOpen() =>
        Result<ReservationCancelledDto>.Failure(Error.Conflict("Shop.ReservationNotOpen", "This reservation is no longer open."));
}
