using MediatR;
using Core.Application.Common;
using Core.Application.Common.Cqrs;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Jobs;
using Core.Domain.Points;

namespace Core.Application.Features.Points.Jobs;

/// <summary>
/// Body of the tracked <c>PointsComeback</c> job (daily): a member whose accepted check-in comes 14 or more gym-local days after
/// their previous one earns the <c>Comeback14</c> rule once for that check-in (idempotency key <c>comeback:{checkInId}</c>). The
/// first check-in of a member is never a comeback. Returns how many comebacks were paid.
/// </summary>
public sealed record RunPointsComebackCommand : ICommand<int>;

public sealed class RunPointsComebackCommandHandler(
    PointsJobGyms gyms,
    IPointsJobRepository jobs,
    IPointsLedger ledger) : IRequestHandler<RunPointsComebackCommand, Result<int>>
{
    private const string Source = "PointsComeback";

    /// <summary>Days away that make a return a comeback.</summary>
    public const int GapDays = 14;

    /// <summary>How far back the job looks, so a few days of downtime lose nothing and an old history is not rewritten.</summary>
    public const int LookBackDays = 30;

    public static string Key(Guid checkInId) => $"comeback:{checkInId}";

    public async Task<Result<int>> Handle(RunPointsComebackCommand request, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var paidCount = 0;
        await gyms.ForEachAsync(Source, async (gymId, zone) =>
        {
            var points = await ledger.GetRulePointsAsync(gymId, PointRuleCodes.Comeback14, cancellationToken);
            if (points is null)
                return;

            var from = GymTime.Today(now, zone).AddDays(-LookBackDays);
            foreach (var comeback in await jobs.ListUnpaidComebacksAsync(gymId, from, GapDays, cancellationToken))
            {
                var paid = await ledger.EarnAsync(new PointsEarnRequest(gymId, comeback.UserId, points.Value, PointReason.Rule, Key(comeback.CheckInId),
                    comeback.CheckedInAt, comeback.LocalDate, RuleCode: PointRuleCodes.Comeback14, SourceType: "Comeback", SourceId: comeback.CheckInId), cancellationToken);
                if (!paid.IsSuccess)
                    gyms.Log.Log(JobLogLevel.Warning, $"Comeback points in gym {gymId} refused: {paid.Error.Code}.", new { gymId, comeback.CheckInId }, source: Source);
                else if (!paid.Value!.WasReplay)
                    paidCount++;
            }
        }, cancellationToken);

        gyms.Log.Log(JobLogLevel.Information, $"Paid {paidCount} comeback(s).", new { paid = paidCount }, source: Source);
        return Result<int>.Success(paidCount);
    }
}
