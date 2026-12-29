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
/// Body of the tracked <c>PointsWeeklyStreak</c> job (daily): counts every gym-local week (Monday to Sunday) that is over into
/// the members' streaks. A week with no visit resets the streak, 1 or 2 visits keep it, 3 or more add 1, and the best streak is
/// kept. <c>StreakWeekStart</c> records the last week counted, so a rerun never counts a week twice and a missed run is caught up
/// (at most <see cref="MaxCatchUpWeeks"/> weeks back). A qualifying week also pays the <c>Streak3</c> rule when the gym gives points for it.
/// Returns how many member-weeks were counted.
/// </summary>
public sealed record RunPointsWeeklyStreakCommand : ICommand<int>;

public sealed class RunPointsWeeklyStreakCommandHandler(
    PointsJobGyms gyms,
    IPointsJobRepository jobs,
    IPointsLedger ledger) : IRequestHandler<RunPointsWeeklyStreakCommand, Result<int>>
{
    private const string Source = "PointsWeeklyStreak";

    /// <summary>How many past weeks one run looks back for a member who was never counted, or was missed for a long time.</summary>
    public const int MaxCatchUpWeeks = 12;

    public async Task<Result<int>> Handle(RunPointsWeeklyStreakCommand request, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var counted = 0;
        await gyms.ForEachAsync(Source, async (gymId, zone) =>
        {
            // The newest week that is completely over: the one before the week the gym-local today is in.
            var lastWeek = GymTime.StartOfWeek(GymTime.Today(now, zone)).AddDays(-7);
            var oldestWeek = lastWeek.AddDays(-7 * (MaxCatchUpWeeks - 1));
            var rows = await jobs.ListStreakRowsAsync(gymId, lastWeek, cancellationToken);
            if (rows.Count == 0)
                return;

            var streak3 = await ledger.GetRulePointsAsync(gymId, PointRuleCodes.Streak3, cancellationToken);
            var visitDates = await jobs.ListAcceptedDatesAsync(gymId, oldestWeek, lastWeek.AddDays(6), cancellationToken);
            var visitsByMember = visitDates.GroupBy(v => v.UserId).ToDictionary(g => g.Key, g => g.Select(v => v.LocalDate).ToList());

            foreach (var row in rows)
            {
                var dates = visitsByMember.GetValueOrDefault(row.UserId) ?? [];
                var (streak, best, week) = (row.StreakWeeks, row.BestStreakWeeks, row.StreakWeekStart);
                var from = week is null ? oldestWeek : week.Value.AddDays(7);
                if (from < oldestWeek)
                    from = oldestWeek;

                for (var weekStart = from; weekStart <= lastWeek; weekStart = weekStart.AddDays(7))
                {
                    var weekEnd = weekStart.AddDays(6);
                    var visits = dates.Count(d => d >= weekStart && d <= weekEnd);
                    (streak, best) = StreakRules.Apply(streak, best, visits);

                    if (visits >= StreakRules.QualifyingVisits && streak3 is { } points)
                    {
                        // Paid before the week is marked as counted: a crash in between pays nothing twice (the key) and loses nothing.
                        var key = $"streak3:{gymId}:{row.UserId}:{weekStart:yyyyMMdd}";
                        var occurredAt = GymTime.LocalDayRangeUtc(weekEnd, zone).EndUtc.AddTicks(-1);
                        var paid = await ledger.EarnAsync(new PointsEarnRequest(gymId, row.UserId, points, PointReason.Rule, key, occurredAt, weekEnd,
                            RuleCode: PointRuleCodes.Streak3, SourceType: "StreakWeek", SourceId: null), cancellationToken);
                        if (!paid.IsSuccess)
                            gyms.Log.Log(JobLogLevel.Warning, $"Streak3 points for a member of gym {gymId} refused: {paid.Error.Code}.", new { gymId, row.UserId, weekStart }, source: Source);
                    }

                    if (!await jobs.TrySetStreakAsync(gymId, row.UserId, week, streak, best, weekStart, cancellationToken))
                        break; // Another run counted this week first: leave the rest to the next run.
                    week = weekStart;
                    counted++;
                }
            }
        }, cancellationToken);

        gyms.Log.Log(JobLogLevel.Information, $"Counted {counted} member week(s) into streaks.", new { counted }, source: Source);
        return Result<int>.Success(counted);
    }
}
