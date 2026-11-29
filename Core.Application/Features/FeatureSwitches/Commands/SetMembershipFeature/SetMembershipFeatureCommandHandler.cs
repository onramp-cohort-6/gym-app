using System.Text.Json;
using MediatR;
using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Features;

namespace Core.Application.Features.FeatureSwitches.Commands.SetMembershipFeature;

public sealed class SetMembershipFeatureCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository memberships,
    IFeatureSwitchRepository switches,
    IActivityLogService activityLogService) : IRequestHandler<SetMembershipFeatureCommand, Result>
{
    public async Task<Result> Handle(SetMembershipFeatureCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (!await WorkspaceAdminGuard.IsAdminAsync(caller, request.WorkspaceId, memberships, cancellationToken))
            return Result.Failure(Error.Forbidden("Workspace.NotAdmin", "You must be an admin of this workspace to change member feature switches."));

        if (!FeatureRegistry.IsKnown(request.Key))
            return Result.Failure(Error.NotFound("Feature.Unknown", "Unknown feature."));

        var membership = await memberships.GetAsync(request.UserId, request.WorkspaceId, cancellationToken);
        if (membership is null)
            return Result.Failure(Error.NotFound("Workspace.MemberNotFound", "That user is not a member of this workspace."));

        if (!request.Enabled && FeatureSwitchRules.Protected.Contains(request.Key))
            return Result.Failure(Error.Conflict("Feature.Protected", "This feature cannot be switched off."));

        var rows = await switches.GetApplicableAsync([request.Key], request.WorkspaceId, membership.Id, cancellationToken);
        var available = FeatureSwitchRules.IsOn(rows, request.Key, FeatureLevel.Platform, Guid.Empty) &&
                        FeatureSwitchRules.IsOn(rows, request.Key, FeatureLevel.Organisation, request.WorkspaceId);
        if (!available)
            return Result.Failure(Error.Conflict("Feature.NotAvailable", "This feature is switched off for the platform or the organisation."));

        await switches.SetAsync(request.Key, FeatureLevel.Membership, membership.Id, request.Enabled, cancellationToken);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: request.WorkspaceId,
            entityType: "WorkspaceMembership",
            entityId: membership.Id,
            action: "FeatureSwitchedMembership",
            metadata: JsonSerializer.Serialize(new { key = request.Key, enabled = request.Enabled, userId = request.UserId }),
            cancellationToken: cancellationToken);

        return Result.Success();
    }
}
