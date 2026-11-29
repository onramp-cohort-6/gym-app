using System.Text.Json;
using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Application.Features.Platform.Commands.SetMfaResetDelegation;

public sealed class SetMfaResetDelegationCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceRepository workspaceRepository,
    IActivityLogService activityLogService) : IRequestHandler<SetMfaResetDelegationCommand, Result>
{
    public async Task<Result> Handle(SetMfaResetDelegationCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (!caller.IsPlatformAdmin)
            return Result.Failure(Error.Forbidden("Auth.Forbidden", "Only a platform admin can delegate MFA reset."));

        var workspace = await workspaceRepository.GetByIdAsync(request.WorkspaceId, cancellationToken);
        if (workspace is null)
            return Result.Failure(Error.NotFound("Workspace.NotFound", "Workspace not found."));
        if (workspace.Kind != WorkspaceKind.Managed)
            return Result.Failure(Error.Conflict(
                "Workspace.NotManaged", "MFA reset can only be delegated to a Managed organisation."));

        workspace.MfaResetDelegated = request.Delegated;
        await workspaceRepository.SaveChangesAsync(cancellationToken);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: request.WorkspaceId,
            entityType: "Workspace",
            entityId: request.WorkspaceId,
            action: request.Delegated ? "MfaResetDelegated" : "MfaResetDelegationRemoved",
            metadata: JsonSerializer.Serialize(new { delegated = request.Delegated }),
            cancellationToken: cancellationToken);

        return Result.Success();
    }
}
