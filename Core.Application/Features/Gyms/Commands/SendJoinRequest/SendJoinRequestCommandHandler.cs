using MediatR;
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
    IActivityLogService activityLog) : IRequestHandler<SendJoinRequestCommand, Result<MyJoinRequestDto>>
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

        var existing = await memberships.GetAsync(caller.UserId, gym.GymId, cancellationToken);
        if (existing is { Status: MembershipStatus.Active })
            return Result<MyJoinRequestDto>.Failure(AlreadyMember);
        if (existing is { Status: MembershipStatus.Pending })
            return Waiting(existing, gym);

        // M1.23-C (#611) adds its checks here, in this order: hourly limit, 7-day wait, cap of 3, block.

        var (membership, created) = await NewGymMembership.CreateAsync(
            memberships, gymRepository, activityLog,
            caller.UserId, gym.GymId, pending: true, JoinSource.Directory, null, cancellationToken);
        if (!created && membership is not { Status: MembershipStatus.Pending })
            return Result<MyJoinRequestDto>.Failure(AlreadyMember);

        return Waiting(membership!, gym);
    }

    private static Result<MyJoinRequestDto> Waiting(WorkspaceMembership membership, DirectoryGymDto gym) =>
        Result<MyJoinRequestDto>.Success(JoinRequestMapping.ToDto(membership, gym.Name, gym.LogoUrl));
}
