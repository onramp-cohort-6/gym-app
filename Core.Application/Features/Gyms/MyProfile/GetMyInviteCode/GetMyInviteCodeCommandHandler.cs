using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Gyms.MyProfile.GetMyInviteCode;

public sealed class GetMyInviteCodeCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IMemberProfileRepository memberProfileRepository) : IRequestHandler<GetMyInviteCodeCommand, Result<InviteCodeDto>>
{
    private const int MaxAttempts = 8;

    public async Task<Result<InviteCodeDto>> Handle(GetMyInviteCodeCommand request, CancellationToken cancellationToken)
    {
        var membership = await MyGymMembership.GetAsync(callerContextService, workspaceMembershipRepository, cancellationToken);
        if (!membership.IsSuccess)
            return Result<InviteCodeDto>.Failure(membership.Error);

        var profile = await memberProfileRepository.GetOrCreateAsync(
            membership.Value!.Id, membership.Value.WorkspaceId, cancellationToken);
        if (profile.InviteCode is { } existing)
            return Result<InviteCodeDto>.Success(new InviteCodeDto(existing));

        for (var attempt = 0; attempt < MaxAttempts; attempt++)
        {
            var code = await memberProfileRepository.TrySetInviteCodeAsync(
                membership.Value.Id, JoinCodes.GenerateInviteCode(), cancellationToken);
            if (code is not null)
                return Result<InviteCodeDto>.Success(new InviteCodeDto(code));
        }

        return Result<InviteCodeDto>.Failure(Error.Failure("Gym.InviteCodeUnavailable", "Could not make an invite code. Try again."));
    }
}
