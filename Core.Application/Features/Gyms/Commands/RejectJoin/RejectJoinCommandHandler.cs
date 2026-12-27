using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Gyms.Contracts;
using Core.Domain.Identity;

namespace Core.Application.Features.Gyms.Commands.RejectJoin;

public sealed class RejectJoinCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository memberships,
    IActivityLogService activityLog,
    IGymNotifier notifier) : IRequestHandler<RejectJoinCommand, Result<JoinDecisionDto>>
{
    public Task<Result<JoinDecisionDto>> Handle(RejectJoinCommand request, CancellationToken cancellationToken) =>
        JoinDecisions.DecideAsync(
            callerContextService, memberships, activityLog, notifier, request.UserId, MembershipStatus.Rejected, request.Reason, cancellationToken);
}
