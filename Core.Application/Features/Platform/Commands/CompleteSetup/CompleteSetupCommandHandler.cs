using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Policy;
using Core.Domain.Identity;

namespace Core.Application.Features.Platform.Commands.CompleteSetup;

public sealed class CompleteSetupCommandHandler(
    ICallerContextService callerContextService,
    IInstallationSettingsWriter installationSettingsWriter,
    IOrganisationPolicy policy,
    IActivityLogService activityLogService) : IRequestHandler<CompleteSetupCommand, Result>
{
    public async Task<Result> Handle(CompleteSetupCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (!caller.IsPlatformAdmin)
            return Result.Failure(Error.Forbidden("Auth.Forbidden", "Only a platform admin can complete the setup."));

        var snapshot = await policy.GetSnapshotAsync(cancellationToken);
        if (snapshot.SetupCompleted)
            return Result.Success();

        await installationSettingsWriter.SetSetupCompletedAsync(true, cancellationToken);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: caller.WorkspaceId,
            entityType: "AppSettings",
            entityId: AppSettings.SingletonId,
            action: "SetupCompleted",
            metadata: null,
            cancellationToken: cancellationToken);

        return Result.Success();
    }
}
