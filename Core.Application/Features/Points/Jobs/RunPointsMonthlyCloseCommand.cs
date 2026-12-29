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
/// Body of the tracked <c>PointsMonthlyClose</c> job (daily): once a gym-local month is over, stores its ranking as a
/// <see cref="LeaderboardSnapshot"/>. Members are the same as on the live board (role Member, active, not hidden) with the points
/// they earned in that month (shop refunds are not earnings); equal points share a rank (1, 1, 3). A gym that already has the
/// snapshot is left alone, so a rerun or a parallel run adds nothing. Returns how many snapshots were stored.
/// </summary>
public sealed record RunPointsMonthlyCloseCommand : ICommand<int>;

public sealed class RunPointsMonthlyCloseCommandHandler(
    PointsJobGyms gyms,
    IPointsJobRepository jobs) : IRequestHandler<RunPointsMonthlyCloseCommand, Result<int>>
{
    private const string Source = "PointsMonthlyClose";

    public async Task<Result<int>> Handle(RunPointsMonthlyCloseCommand request, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var stored = 0;
        await gyms.ForEachAsync(Source, async (gymId, zone) =>
        {
            var today = GymTime.Today(now, zone);
            var periodStart = new DateOnly(today.Year, today.Month, 1).AddMonths(-1);
            var periodEnd = periodStart.AddMonths(1).AddDays(-1);
            if (await jobs.SnapshotExistsAsync(gymId, periodStart, cancellationToken))
                return;

            var startUtc = GymTime.LocalDayRangeUtc(periodStart, zone).StartUtc;
            var endUtc = GymTime.LocalDayRangeUtc(periodEnd, zone).EndUtc;
            var ranked = (await jobs.ListEarnedInPeriodAsync(gymId, startUtc, endUtc, cancellationToken))
                .OrderByDescending(r => r.Points).ThenBy(r => r.UserId).ToList();

            var snapshot = new LeaderboardSnapshot
            {
                Id = Guid.NewGuid(), WorkspaceId = gymId, Period = LeaderboardPeriod.Month,
                PeriodStart = periodStart, PeriodEnd = periodEnd, ClosedAt = now,
            };
            var rank = 0;
            for (var i = 0; i < ranked.Count; i++)
            {
                if (i == 0 || ranked[i].Points != ranked[i - 1].Points)
                    rank = i + 1;
                snapshot.Entries.Add(new LeaderboardEntry
                {
                    Id = Guid.NewGuid(), WorkspaceId = gymId, SnapshotId = snapshot.Id, UserId = ranked[i].UserId, Rank = rank, Points = ranked[i].Points,
                });
            }

            if (await jobs.TryAddSnapshotAsync(snapshot, cancellationToken))
            {
                stored++;
                gyms.Log.Log(JobLogLevel.Information, $"Closed {periodStart:yyyy-MM} for gym {gymId} with {ranked.Count} ranked member(s).",
                    new { gymId, periodStart, ranked = ranked.Count }, source: Source);
            }
        }, cancellationToken);

        gyms.Log.Log(JobLogLevel.Information, $"Stored {stored} monthly snapshot(s).", new { stored }, source: Source);
        return Result<int>.Success(stored);
    }
}
