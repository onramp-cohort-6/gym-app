using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;

namespace Core.Application.Features.Platform.Commands.EndSupportSession;

public sealed class EndSupportSessionCommandHandler(
    ICallerContextService callerContextService,
    IActivityLogService activityLogService) : IRequestHandler<EndSupportSessionCommand, Result>
{
    public async Task<Result> Handle(EndSupportSessionCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (!caller.IsSupportSession)
            return Result.Failure(Error.Conflict("SupportSession.NotActive", "You are not in a support session."));

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: caller.WorkspaceId,
            entityType: "Workspace",
            entityId: caller.WorkspaceId,
            action: "SupportSessionEnded",
            metadata: null,
            cancellationToken: cancellationToken);

        return Result.Success();
    }
}
