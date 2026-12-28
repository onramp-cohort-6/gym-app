using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Gyms.Queries.GetGymMember;

public sealed class GetGymMemberQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceRepository workspaces,
    IGymMemberQueryRepository memberRepository) : IRequestHandler<GetGymMemberQuery, Result<GymMemberDetailDto>>
{
    public async Task<Result<GymMemberDetailDto>> Handle(GetGymMemberQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<GymMemberDetailDto>.Failure(callerResult.Error);

        // users.read survives in a Personal workspace, so the gym check is separate.
        var workspace = await workspaces.GetByIdAsync(callerResult.Value!.WorkspaceId, cancellationToken);
        if (workspace is null || !workspace.IsGym)
            return Result<GymMemberDetailDto>.Failure(Error.Forbidden("Gym.NotAGym", "This workspace is not a gym."));

        var record = await memberRepository.GetAsync(callerResult.Value!.WorkspaceId, request.UserId, cancellationToken);
        return record is null
            ? Result<GymMemberDetailDto>.Failure(Error.NotFound("Member.NotFound", "Member not found in this gym."))
            : Result<GymMemberDetailDto>.Success(GymMemberMapping.ToDetail(record));
    }
}
