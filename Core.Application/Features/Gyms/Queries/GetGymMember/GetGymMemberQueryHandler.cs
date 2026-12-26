using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Gyms.Queries.GetGymMember;

public sealed class GetGymMemberQueryHandler(
    ICallerContextService callerContextService,
    IGymMemberQueryRepository memberRepository) : IRequestHandler<GetGymMemberQuery, Result<GymMemberDetailDto>>
{
    public async Task<Result<GymMemberDetailDto>> Handle(GetGymMemberQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<GymMemberDetailDto>.Failure(callerResult.Error);

        var record = await memberRepository.GetAsync(callerResult.Value!.WorkspaceId, request.UserId, cancellationToken);
        return record is null
            ? Result<GymMemberDetailDto>.Failure(Error.NotFound("Member.NotFound", "Member not found in this gym."))
            : Result<GymMemberDetailDto>.Success(GymMemberMapping.ToDetail(record));
    }
}
