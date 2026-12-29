using MediatR;
using Core.Application.Common;
using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Gyms.MyProfile;
using Core.Application.Features.Points.Contracts;
using Core.Domain.Points;

namespace Core.Application.Features.Points.Queries.GetMyBadges;

/// <summary>All 8 badges with the caller's progress and how many they earned (<c>GET /me/badges</c>). Reads only: awarding is done by the check-in and the badge job.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymCheckIn)]
public sealed record GetMyBadgesQuery : IQuery<BadgesDto>;

public sealed class GetMyBadgesQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IBadgeRepository badges) : IRequestHandler<GetMyBadgesQuery, Result<BadgesDto>>
{
    public async Task<Result<BadgesDto>> Handle(GetMyBadgesQuery request, CancellationToken cancellationToken)
    {
        var membership = await MyGymMembership.GetAsync(callerContextService, membershipRepository, cancellationToken);
        if (!membership.IsSuccess)
            return Result<BadgesDto>.Failure(membership.Error);
        var (gymId, userId) = (membership.Value!.WorkspaceId, membership.Value.UserId);

        var all = await badges.ListBadgesAsync(cancellationToken);
        var earned = await badges.GetEarnedAsync(gymId, userId, cancellationToken);
        var facts = await badges.GetFactsAsync(gymId, userId, cancellationToken);

        var items = all.Select(b =>
        {
            var (current, target) = BadgeRules.Progress(b.Code, facts);
            var isEarned = earned.TryGetValue(b.Id, out var at);
            // An earned badge stays earned even if the numbers have dropped since (a streak that broke).
            return new BadgeDto(b.Code, b.Name, b.Description, b.IconKey, isEarned, isEarned ? at : null, isEarned ? target : current, target);
        }).ToList();
        return Result<BadgesDto>.Success(new BadgesDto(items.Count(i => i.IsEarned), items));
    }
}
