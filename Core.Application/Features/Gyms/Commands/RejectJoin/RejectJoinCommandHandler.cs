using MediatR;
using Microsoft.Extensions.Logging;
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
    IGymNotifier notifier,
    ILogger<RejectJoinCommandHandler> logger) : IRequestHandler<RejectJoinCommand, Result<JoinDecisionDto>>
{
    public Task<Result<JoinDecisionDto>> Handle(RejectJoinCommand request, CancellationToken cancellationToken) =>
        JoinDecisions.DecideAsync(
            callerContextService, memberships, activityLog, notifier, logger, request.UserId, MembershipStatus.Rejected, request.Reason, cancellationToken);
}
