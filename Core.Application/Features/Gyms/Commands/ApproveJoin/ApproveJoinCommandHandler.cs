using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Gyms.Contracts;
using Core.Domain.Identity;

namespace Core.Application.Features.Gyms.Commands.ApproveJoin;

public sealed class ApproveJoinCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository memberships,
    IActivityLogService activityLog,
    IGymNotifier notifier,
    IGymMembershipEvents membershipEvents,
    ILogger<ApproveJoinCommandHandler> logger) : IRequestHandler<ApproveJoinCommand, Result<JoinDecisionDto>>
{
    public async Task<Result<JoinDecisionDto>> Handle(ApproveJoinCommand request, CancellationToken cancellationToken)
    {
        var result = await JoinDecisions.DecideAsync(
            callerContextService, memberships, activityLog, notifier, logger, request.UserId, MembershipStatus.Active, null, cancellationToken);
        if (result.IsSuccess)
            await membershipEvents.MemberActivatedAsync((await callerContextService.GetAsync(cancellationToken)).Value!.WorkspaceId, request.UserId, cancellationToken);
        return result;
    }
}
