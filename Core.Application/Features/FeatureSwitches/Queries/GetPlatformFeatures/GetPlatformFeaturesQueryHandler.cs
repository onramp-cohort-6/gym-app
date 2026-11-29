using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Features;

namespace Core.Application.Features.FeatureSwitches.Queries.GetPlatformFeatures;

public sealed class GetPlatformFeaturesQueryHandler(
    ICallerContextService callerContextService,
    IFeatureSwitchRepository switches) : IRequestHandler<GetPlatformFeaturesQuery, Result<IReadOnlyList<FeatureSwitchItem>>>
{
    public async Task<Result<IReadOnlyList<FeatureSwitchItem>>> Handle(GetPlatformFeaturesQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<IReadOnlyList<FeatureSwitchItem>>.Failure(callerResult.Error);

        if (!callerResult.Value!.IsPlatformAdmin)
            return Result<IReadOnlyList<FeatureSwitchItem>>.Failure(Error.Forbidden(
                "Auth.Forbidden", "Only a platform admin can read the platform feature switches."));

        var rows = await switches.GetByLevelAsync(FeatureLevel.Platform, Guid.Empty, cancellationToken);
        return Result<IReadOnlyList<FeatureSwitchItem>>.Success(FeatureSwitchRules.Build(rows, _ => true));
    }
}
