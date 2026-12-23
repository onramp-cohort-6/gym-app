using MediatR;
using Core.Application.Common;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Points.Contracts;
using Core.Domain.Points;

namespace Core.Application.Features.Points.Queries.GetMyPoints;

public sealed class GetMyPointsQueryHandler(
    ICallerContextService callerContextService,
    IPointsQueryRepository points,
    IGymTimeZoneProvider gymTimeZoneProvider) : IRequestHandler<GetMyPointsQuery, Result<PointsSummaryDto>>
{
    /// <summary>The weekly visit bonuses by visits in the gym-local week (ER v4.2: the 3rd is the streak rule, 6 and 7 are seeded switched off).</summary>
    public static readonly IReadOnlyDictionary<int, string> VisitBonusRules = new Dictionary<int, string>
    {
        [3] = PointRuleCodes.Streak3, [4] = PointRuleCodes.Streak4, [5] = PointRuleCodes.Streak5,
        [6] = PointRuleCodes.Visit6, [7] = PointRuleCodes.Visit7,
    };

    public const int WeekTarget = 3;

    public async Task<Result<PointsSummaryDto>> Handle(GetMyPointsQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<PointsSummaryDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var zoneResult = await gymTimeZoneProvider.GetAsync(caller.WorkspaceId, cancellationToken);
        if (!zoneResult.IsSuccess)
            return Result<PointsSummaryDto>.Failure(zoneResult.Error);

        var now = DateTimeOffset.UtcNow;
        var (weekStart, weekEnd) = GymTime.WeekRange(GymTime.Today(now, zoneResult.Value!));

        var summary = await points.GetMemberPointsAsync(caller.UserId, cancellationToken);
        var levels = await points.GetLevelsAsync(cancellationToken);
        var weekDays = await points.GetAcceptedCheckInDatesAsync(caller.UserId, weekStart, weekEnd, cancellationToken);
        var rules = await points.GetPayingRulesAsync([.. VisitBonusRules.Values], cancellationToken);
        var window = await points.GetActiveWindowAsync(now, cancellationToken);

        var lifetime = summary?.LifetimePoints ?? 0;
        var level = levels.LastOrDefault(l => l.MinLifetimePoints <= lifetime) ?? levels.FirstOrDefault();
        if (level is null)
            return Result<PointsSummaryDto>.Failure(Error.Failure("Points.LevelsMissing", "The levels are not set up."));
        var next = levels.FirstOrDefault(l => l.MinLifetimePoints > lifetime);

        var bonuses = VisitBonusRules
            .Where(b => rules.ContainsKey(b.Value))
            .Select(b => new WeekBonusDto(b.Key, rules[b.Value]))
            .ToList();

        return Result<PointsSummaryDto>.Success(new PointsSummaryDto(
            summary?.Balance ?? 0,
            lifetime,
            new LevelDto(level.LevelNumber, level.Name, level.MinLifetimePoints),
            next is null ? null : new LevelDto(next.LevelNumber, next.Name, next.MinLifetimePoints),
            next is null ? null : next.MinLifetimePoints - lifetime,
            summary?.StreakWeeks ?? 0,
            summary?.BestStreakWeeks ?? 0,
            weekDays.Count,
            WeekTarget,
            weekDays,
            bonuses,
            window is null ? null : new ActiveDoubleWindowDto(window.Name, window.EndsAt, window.Multiplier)));
    }
}
