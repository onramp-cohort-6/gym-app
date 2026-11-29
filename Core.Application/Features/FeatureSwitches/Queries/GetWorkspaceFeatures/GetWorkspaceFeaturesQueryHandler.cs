using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Features;

namespace Core.Application.Features.FeatureSwitches.Queries.GetWorkspaceFeatures;

public sealed class GetWorkspaceFeaturesQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceRepository workspaces,
    IFeatureSwitchRepository switches) : IRequestHandler<GetWorkspaceFeaturesQuery, Result<IReadOnlyList<FeatureSwitchItem>>>
{
    public async Task<Result<IReadOnlyList<FeatureSwitchItem>>> Handle(GetWorkspaceFeaturesQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<IReadOnlyList<FeatureSwitchItem>>.Failure(callerResult.Error);

        if (!callerResult.Value!.IsPlatformAdmin)
            return Result<IReadOnlyList<FeatureSwitchItem>>.Failure(Error.Forbidden(
                "Auth.Forbidden", "Only a platform admin can read the organisation feature switches."));

        if (!await workspaces.ExistsAsync(request.WorkspaceId, cancellationToken))
            return Result<IReadOnlyList<FeatureSwitchItem>>.Failure(Error.NotFound("Workspace.NotFound", "Workspace not found."));

        var platform = await switches.GetByLevelAsync(FeatureLevel.Platform, Guid.Empty, cancellationToken);
        var own = await switches.GetByLevelAsync(FeatureLevel.Organisation, request.WorkspaceId, cancellationToken);

        return Result<IReadOnlyList<FeatureSwitchItem>>.Success(FeatureSwitchRules.Build(
            own, key => FeatureSwitchRules.IsOn(platform, key, FeatureLevel.Platform, Guid.Empty)));
    }
}
