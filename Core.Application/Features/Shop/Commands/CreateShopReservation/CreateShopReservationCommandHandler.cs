using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Gyms;
using Core.Application.Features.Gyms.MyProfile;
using Core.Application.Features.Shop.Contracts;
using Core.Domain.Gyms;
using Core.Domain.Points;
using Core.Domain.Shop;

namespace Core.Application.Features.Shop.Commands.CreateShopReservation;

public sealed class CreateShopReservationCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IShopRepository shop,
    IGymRepository gymRepository,
    IPointsLedger pointsLedger,
    IActivityLogService activityLogService,
    ILogger<CreateShopReservationCommandHandler> logger) : IRequestHandler<CreateShopReservationCommand, Result<ReservationCreatedDto>>
{
    public async Task<Result<ReservationCreatedDto>> Handle(CreateShopReservationCommand command, CancellationToken cancellationToken)
    {
        var membership = await MyGymMembership.GetAsync(callerContextService, workspaceMembershipRepository, cancellationToken);
        if (!membership.IsSuccess)
            return Result<ReservationCreatedDto>.Failure(membership.Error);
        var gymId = membership.Value!.WorkspaceId;
        var userId = membership.Value.UserId;

        var request = command.Request;
        var item = await shop.PeekItemAsync(request.ItemId, cancellationToken);
        if (item is null || !item.IsActive)
            return Result<ReservationCreatedDto>.Failure(Error.NotFound("Shop.ItemNotFound", "Product not found."));
        if (request.Quantity > item.MaxPerReservation)
            return Result<ReservationCreatedDto>.Failure(Error.Validation("Shop.QuantityAboveMax", $"You can reserve at most {item.MaxPerReservation} of this product."));

        var withPoints = request.PayWith == PayWith.Points;
        if (withPoints && item.PointsPrice is null)
            return Result<ReservationCreatedDto>.Failure(Error.Validation("Shop.PointsNotAccepted", "This product cannot be bought with points."));
        var pointsToSpend = withPoints ? (long)item.PointsPrice!.Value * request.Quantity : 0;
        if (pointsToSpend > int.MaxValue)
            return Result<ReservationCreatedDto>.Failure(Error.Conflict("Shop.InsufficientPoints", "You do not have enough points."));

        // Older gyms may have no settings row yet, and the reservation number lives there.
        if (await gymRepository.GetSettingsAsync(gymId, cancellationToken) is null)
        {
            var code = await JoinCodes.GenerateUniqueAsync(gymRepository, cancellationToken);
            if (code is null)
                return Result<ReservationCreatedDto>.Failure(Error.Failure("Gym.JoinCodeUnavailable", "Could not prepare the gym. Try again."));
            // Two first reservations at once both try to insert the row: the loser reads the winner's row instead of failing.
            if (!await gymRepository.TrySaveNewSettingsAsync(new GymSettings { WorkspaceId = gymId, JoinCode = code, CheckInQrToken = JoinCodes.GenerateQrToken() }, cancellationToken)
                && await gymRepository.GetSettingsAsync(gymId, cancellationToken) is null)
                return Result<ReservationCreatedDto>.Failure(Error.Failure("Gym.JoinCodeUnavailable", "Could not prepare the gym. Try again."));
        }

        var now = DateTimeOffset.UtcNow;
        var reservationId = Guid.NewGuid();

        // Stock, points, the number and the reservation are saved together or not at all. The row locks are taken in one fixed order
        // (product, member points, gym counter) so two reservations cannot wait on each other.
        var created = await shop.RunInTransactionAsync(async () =>
        {
            // The execution strategy may run this again after a failure whose commit did go through: if the reservation is already
            // there, answer with it instead of taking stock and points a second time.
            var existing = await shop.GetReservationAsync(reservationId, cancellationToken);
            if (existing is not null)
                return Result<(ShopReservation, int?)>.Success((existing, (await pointsLedger.GetSummaryAsync(gymId, userId, cancellationToken)).Balance));

            if (!await shop.TryTakeStockAsync(item.Id, request.Quantity, now, cancellationToken))
                return Result<(ShopReservation, int?)>.Failure(Error.Conflict("Shop.OutOfStock", "This item is out of stock."));

            Guid? spendId = null;
            int? balance = null;
            if (withPoints)
            {
                var spend = await pointsLedger.SpendAsync(new PointsSpendRequest(
                    gymId, userId, (int)pointsToSpend, PointReason.ShopSpend, $"shop-reserve:{reservationId}", now,
                    SourceType: "ShopReservation", SourceId: reservationId), cancellationToken);
                if (!spend.IsSuccess)
                    return Result<(ShopReservation, int?)>.Failure(spend.Error.Code == "Points.InsufficientBalance"
                        ? Error.Conflict("Shop.InsufficientPoints", "You do not have enough points.")
                        : spend.Error);
                (spendId, balance) = (spend.Value!.TransactionId, spend.Value.Balance);
            }

            var number = await shop.TakeNextReservationNumberAsync(gymId, cancellationToken);
            if (number is null)
                return Result<(ShopReservation, int?)>.Failure(Error.Failure("Gym.SettingsMissing", "The gym is not ready for reservations."));

            var reservation = new ShopReservation
            {
                Id = reservationId, WorkspaceId = gymId, ReservationNumber = number.Value, UserId = userId, ItemId = item.Id,
                Quantity = request.Quantity, Status = ShopReservationStatus.Reserved,
                PayWith = withPoints ? ShopPayWith.Points : ShopPayWith.Counter,
                PointsSpent = (int)pointsToSpend, SpendTransactionId = spendId,
                ReservedAt = now, ExpiresAt = now.AddHours(item.ReservationValidHours),
            };
            shop.Add(reservation);
            await shop.SaveChangesAsync(cancellationToken);
            // Paying at the counter spends nothing, so the balance is only read for the answer. It is read here, before the commit,
            // so nothing after the commit can fail the request (a failed request frees the idempotency key and a retry would reserve twice).
            balance ??= (await pointsLedger.GetSummaryAsync(gymId, userId, cancellationToken)).Balance;
            return Result<(ShopReservation, int?)>.Success((reservation, balance));
        }, cancellationToken);
        if (!created.IsSuccess)
            return Result<ReservationCreatedDto>.Failure(created.Error);

        var (saved, balanceAfter) = created.Value;

        // Everything after the commit must not fail the request: a non-2xx answer frees the idempotency key and a retry would
        // reserve again. So no request token here, and a log failure is only logged.
        try
        {
            await activityLogService.LogAsync(userId, gymId, "ShopReservation", saved.Id, "Created", cancellationToken: CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Activity log for shop reservation {ReservationId} failed after the commit", saved.Id);
        }

        return Result<ReservationCreatedDto>.Success(new ReservationCreatedDto(
            saved.Id, $"R-{saved.ReservationNumber:D4}", ReservationStatus.Reserved, saved.ReservedAt, saved.ExpiresAt,
            saved.PointsSpent, withPoints ? 0m : item.Price * saved.Quantity, balanceAfter ?? 0));
    }
}
