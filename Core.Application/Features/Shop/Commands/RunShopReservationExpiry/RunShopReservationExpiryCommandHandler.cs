using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Jobs;

namespace Core.Application.Features.Shop.Commands.RunShopReservationExpiry;

public sealed class RunShopReservationExpiryCommandHandler(
    IShopRepository shop,
    IPointsLedger pointsLedger,
    ITenantScope tenantScope,
    IJobExecutionContextAccessor executionContextAccessor,
    ILogger<RunShopReservationExpiryCommandHandler> logger) : IRequestHandler<RunShopReservationExpiryCommand, Result<int>>
{
    /// <summary>Reservations handled per run; a bigger backlog is finished by the next runs.</summary>
    private const int BatchSize = 200;

    public async Task<Result<int>> Handle(RunShopReservationExpiryCommand request, CancellationToken cancellationToken)
    {
        var context = executionContextAccessor.Current;
        var now = DateTimeOffset.UtcNow;

        // The job works for every gym, so the tenant filter is off while it runs.
        using var bypass = tenantScope.Bypass("shop reservation expiry: reservations of all gyms whose valid time has passed");
        var due = await shop.ListDueReservationsAsync(now, BatchSize, cancellationToken);

        int expired = 0, skipped = 0, failed = 0, pointsReturned = 0;
        foreach (var reservation in due)
        {
            try
            {
                // Each reservation is its own transaction: one failure never blocks the others, and a retry is safe because the
                // conditional UPDATE and the refund key each succeed once.
                var done = await shop.RunInTransactionAsync(async () =>
                {
                    // A member cancelling or staff fulfilling at this moment wins: then there is nothing to expire.
                    if (!await shop.TryExpireReservationAsync(reservation.Id, now, cancellationToken))
                        return Result<bool>.Success(false);

                    await shop.ReturnStockAsync(reservation.ItemId, reservation.Quantity, now, cancellationToken);
                    if (reservation.PointsSpent > 0)
                    {
                        var refund = await pointsLedger.RefundAsync(new PointsRefundRequest(
                            reservation.WorkspaceId, reservation.UserId, reservation.PointsSpent, $"shop-expire:{reservation.Id}", now,
                            SourceType: "ShopReservation", SourceId: reservation.Id), cancellationToken);
                        if (!refund.IsSuccess)
                            return Result<bool>.Failure(refund.Error);
                    }

                    return Result<bool>.Success(true);
                }, cancellationToken);

                if (!done.IsSuccess)
                {
                    failed++;
                    logger.LogError("Could not expire shop reservation {ReservationId}: {Code}", reservation.Id, done.Error.Code);
                }
                else if (done.Value)
                {
                    expired++;
                    pointsReturned += reservation.PointsSpent;
                }
                else
                {
                    skipped++;
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                failed++;
                logger.LogError(ex, "Could not expire shop reservation {ReservationId}", reservation.Id);
            }
        }

        context.Log(JobLogLevel.Information,
            $"{due.Count} due reservation(s): {expired} expired ({pointsReturned} points returned), {skipped} already handled, {failed} failed.",
            new { Due = due.Count, expired, skipped, failed, pointsReturned }, source: "ShopReservationExpiry");
        context.ReportProgress(due.Count, due.Count, $"{due.Count} due");

        return Result<int>.Success(expired);
    }
}
