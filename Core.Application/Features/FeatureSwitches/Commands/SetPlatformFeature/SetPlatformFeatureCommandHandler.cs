using System.Text.Json;
using MediatR;
using Core.Application.Common;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Features;

namespace Core.Application.Features.FeatureSwitches.Commands.SetPlatformFeature;

public sealed class SetPlatformFeatureCommandHandler(
    ICallerContextService callerContextService,
    IFeatureSwitchRepository switches,
    IActivityLogService activityLogService) : IRequestHandler<SetPlatformFeatureCommand, Result>
{
    public async Task<Result> Handle(SetPlatformFeatureCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (!caller.IsPlatformAdmin)
            return Result.Failure(Error.Forbidden("Auth.Forbidden", "Only a platform admin can change platform feature switches."));

        if (!FeatureRegistry.IsKnown(request.Key))
            return Result.Failure(Error.NotFound("Feature.Unknown", "Unknown feature."));

        if (!request.Enabled && FeatureSwitchRules.Protected.Contains(request.Key))
            return Result.Failure(Error.Conflict("Feature.Protected", "This feature cannot be switched off."));

        await switches.SetAsync(request.Key, FeatureLevel.Platform, Guid.Empty, request.Enabled, cancellationToken);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: caller.WorkspaceId,
            entityType: "Feature",
            entityId: Guid.Empty,
            action: "FeatureSwitchedPlatform",
            metadata: JsonSerializer.Serialize(new { key = request.Key, enabled = request.Enabled }),
            cancellationToken: cancellationToken);

        return Result.Success();
    }
}
