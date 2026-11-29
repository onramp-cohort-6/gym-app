using System.Text.Json;
using MediatR;
using Core.Application.Common;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Features;

namespace Core.Application.Features.FeatureSwitches.Commands.SetWorkspaceFeature;

public sealed class SetWorkspaceFeatureCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceRepository workspaces,
    IFeatureSwitchRepository switches,
    IActivityLogService activityLogService) : IRequestHandler<SetWorkspaceFeatureCommand, Result>
{
    public async Task<Result> Handle(SetWorkspaceFeatureCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (!caller.IsPlatformAdmin)
            return Result.Failure(Error.Forbidden("Auth.Forbidden", "Only a platform admin can change organisation feature switches."));

        if (!FeatureRegistry.IsKnown(request.Key))
            return Result.Failure(Error.NotFound("Feature.Unknown", "Unknown feature."));

        if (!await workspaces.ExistsAsync(request.WorkspaceId, cancellationToken))
            return Result.Failure(Error.NotFound("Workspace.NotFound", "Workspace not found."));

        if (!request.Enabled && FeatureSwitchRules.Protected.Contains(request.Key))
            return Result.Failure(Error.Conflict("Feature.Protected", "This feature cannot be switched off."));

        await switches.SetAsync(request.Key, FeatureLevel.Organisation, request.WorkspaceId, request.Enabled, cancellationToken);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: request.WorkspaceId,
            entityType: "Workspace",
            entityId: request.WorkspaceId,
            action: "FeatureSwitchedOrganisation",
            metadata: JsonSerializer.Serialize(new { key = request.Key, enabled = request.Enabled }),
            cancellationToken: cancellationToken);

        return Result.Success();
    }
}
