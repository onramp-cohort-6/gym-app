using MediatR;
using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Features;

namespace Core.Application.Features.FeatureSwitches.Queries.GetMembershipFeatures;

public sealed class GetMembershipFeaturesQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository memberships,
    IFeatureSwitchRepository switches) : IRequestHandler<GetMembershipFeaturesQuery, Result<IReadOnlyList<FeatureSwitchItem>>>
{
    public async Task<Result<IReadOnlyList<FeatureSwitchItem>>> Handle(GetMembershipFeaturesQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<IReadOnlyList<FeatureSwitchItem>>.Failure(callerResult.Error);

        if (!await WorkspaceAdminGuard.IsAdminAsync(callerResult.Value!, request.WorkspaceId, memberships, cancellationToken))
            return Result<IReadOnlyList<FeatureSwitchItem>>.Failure(Error.Forbidden(
                "Workspace.NotAdmin", "You must be an admin of this workspace to read member feature switches."));

        var membership = await memberships.GetAsync(request.UserId, request.WorkspaceId, cancellationToken);
        if (membership is null)
            return Result<IReadOnlyList<FeatureSwitchItem>>.Failure(Error.NotFound("Workspace.MemberNotFound", "That user is not a member of this workspace."));

        var platform = await switches.GetByLevelAsync(FeatureLevel.Platform, Guid.Empty, cancellationToken);
        var organisation = await switches.GetByLevelAsync(FeatureLevel.Organisation, request.WorkspaceId, cancellationToken);
        var own = await switches.GetByLevelAsync(FeatureLevel.Membership, membership.Id, cancellationToken);

        return Result<IReadOnlyList<FeatureSwitchItem>>.Success(FeatureSwitchRules.Build(
            own,
            key => FeatureSwitchRules.IsOn(platform, key, FeatureLevel.Platform, Guid.Empty) &&
                   FeatureSwitchRules.IsOn(organisation, key, FeatureLevel.Organisation, request.WorkspaceId)));
    }
}
