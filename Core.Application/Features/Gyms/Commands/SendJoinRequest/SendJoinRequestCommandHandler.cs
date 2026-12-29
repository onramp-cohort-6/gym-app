using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Gyms.Contracts;
using Core.Domain.Identity;

namespace Core.Application.Features.Gyms.Commands.SendJoinRequest;

public sealed class SendJoinRequestCommandHandler(
    ICallerContextService callerContextService,
    IGymDirectoryRepository directory,
    IGymRepository gymRepository,
    IWorkspaceMembershipRepository memberships,
    IGymBlockRepository blocks,
    IActivityLogService activityLog,
    IUserRepository users,
    IGymNotifier notifier,
    ILogger<SendJoinRequestCommandHandler> logger) : IRequestHandler<SendJoinRequestCommand, Result<MyJoinRequestDto>>
{
    private static readonly Error AlreadyMember = Error.Conflict("Gym.AlreadyMember", "You already have a membership in this gym.");

    public async Task<Result<MyJoinRequestDto>> Handle(SendJoinRequestCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await JoinRequestCaller.GetAsync(callerContextService, cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<MyJoinRequestDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        // The account itself, read for this request. The starter verification gate can be switched off.
        if (!caller.HasEmail || !caller.EmailVerified)
            return Result<MyJoinRequestDto>.Failure(Error.Forbidden(
                "JoinRequest.EmailNotVerified", "Verify your email address before asking to join a gym."));

        // Unknown, unlisted and unusable gyms are one answer.
        var gym = await directory.GetAsync(request.GymId, cancellationToken);
        if (gym is null)
            return Result<MyJoinRequestDto>.Failure(Error.NotFound("Directory.GymNotFound", "Gym not found."));

        // One transaction under the person's lock and the person-in-this-gym lock: the limits count and insert in turn for
        // parallel requests to different gyms, and a block cannot slip between its check and the new row.
        var outcome = await blocks.RunExclusiveAsync<(WorkspaceMembership Row, bool Created)>(
            gym.GymId, caller.UserId, lockUserRequests: true,
            () => RequestAsync(caller.UserId, gym.GymId, cancellationToken), cancellationToken);
        if (!outcome.IsSuccess)
            return Result<MyJoinRequestDto>.Failure(outcome.Error);

        var (membership, created) = outcome.Value;
        if (created)
        {
            await NewGymMembership.LogAsync(activityLog, membership, cancellationToken);
            await JoinRequestNotices.TellStaffAsync(gymRepository, users, notifier, logger, membership);
        }

        return Result<MyJoinRequestDto>.Success(JoinRequestMapping.ToDto(membership, gym.Name, gym.LogoUrl));
    }

    private async Task<Result<(WorkspaceMembership, bool)>> RequestAsync(Guid userId, Guid gymId, CancellationToken cancellationToken)
    {
        static Result<(WorkspaceMembership, bool)> Refuse(Error error) => Result<(WorkspaceMembership, bool)>.Failure(error);

        var existing = await memberships.GetAsync(userId, gymId, cancellationToken);
        if (existing is { Status: MembershipStatus.Active })
            return Refuse(AlreadyMember);
        if (existing is { Status: MembershipStatus.Pending })
            return Result<(WorkspaceMembership, bool)>.Success((existing, false));

        // The order is part of the contract: a blocked person gets the same answers as anyone else until the last check.
        var now = DateTimeOffset.UtcNow;
        var counts = await memberships.GetDirectoryRequestCountsAsync(
            userId, gymId, now - JoinRequestLimits.RateWindow, now - JoinRequestLimits.RejectionWait, cancellationToken);
        if (counts.Recent >= JoinRequestLimits.MaxPerWindow)
            return Refuse(Error.TooManyRequests("JoinRequest.RateLimited", "Too many requests. Try again later."));
        if (counts.RejectedRecently)
            return Refuse(Error.Conflict("JoinRequest.TooSoon", "You can ask this gym again 7 days after it declined your request."));
        if (counts.Waiting >= JoinRequestLimits.MaxWaiting)
            return Refuse(Error.Conflict("JoinRequest.TooManyOpen", "You already have 3 waiting requests. Cancel one before sending another."));
        // Says nothing about a block.
        if (await blocks.IsBlockedAsync(gymId, userId, cancellationToken))
            return Refuse(Error.Forbidden("JoinRequest.Unavailable", "You can't send a request to this gym right now."));

        var (membership, created) = await NewGymMembership.CreateAsync(
            memberships, gymRepository, userId, gymId, pending: true, JoinSource.Directory, null, cancellationToken);
        // Only a path without this lock (a staff add, an invite) can have won here.
        if (!created && membership is not { Status: MembershipStatus.Pending })
            return Refuse(AlreadyMember);

        return Result<(WorkspaceMembership, bool)>.Success((membership!, created));
    }
}
