using MediatR;
using Core.Application.Common;
using Core.Application.Common.Cqrs;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Points.Badges;
using Core.Domain.Jobs;

namespace Core.Application.Features.Points.Jobs;

/// <summary>
/// Body of the tracked <c>PointsBadgeCheck</c> job (daily, after the streak job): runs the badge rules for every active member of
/// every gym, so badges that depend on streaks, challenges and invited friends are awarded without waiting for a check-in. Awarding
/// is idempotent (one row per gym, member and badge). Returns how many badges were awarded.
/// </summary>
public sealed record RunPointsBadgeCheckCommand : ICommand<int>;

public sealed class RunPointsBadgeCheckCommandHandler(
    PointsJobGyms gyms,
    IBadgeRepository badges,
    IBadgeAwarder awarder) : IRequestHandler<RunPointsBadgeCheckCommand, Result<int>>
{
    private const string Source = "PointsBadgeCheck";

    public async Task<Result<int>> Handle(RunPointsBadgeCheckCommand request, CancellationToken cancellationToken)
    {
        var awarded = 0;
        await gyms.ForEachAsync(Source, async (gymId, _) =>
        {
            foreach (var userId in await badges.ListActiveMemberIdsAsync(gymId, cancellationToken))
                awarded += (await awarder.CheckAsync(gymId, userId, cancellationToken)).Count;
        }, cancellationToken);

        gyms.Log.Log(JobLogLevel.Information, $"Awarded {awarded} badge(s).", new { awarded }, source: Source);
        return Result<int>.Success(awarded);
    }
}
