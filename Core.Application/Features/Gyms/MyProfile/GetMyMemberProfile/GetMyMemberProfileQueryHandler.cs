using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Gyms.MyProfile.GetMyMemberProfile;

public sealed class GetMyMemberProfileQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IUserRepository userRepository,
    IMemberProfileRepository memberProfileRepository) : IRequestHandler<GetMyMemberProfileQuery, Result<MyProfileDto>>
{
    public async Task<Result<MyProfileDto>> Handle(GetMyMemberProfileQuery request, CancellationToken cancellationToken)
    {
        var membership = await MyGymMembership.GetAsync(callerContextService, workspaceMembershipRepository, cancellationToken);
        if (!membership.IsSuccess)
            return Result<MyProfileDto>.Failure(membership.Error);

        var user = await userRepository.GetByIdAsync(membership.Value!.UserId, cancellationToken);
        if (user is null)
            return Result<MyProfileDto>.Failure(Error.NotFound("User.NotFound", "User not found."));

        var profile = await memberProfileRepository.GetAsync(membership.Value.Id, cancellationToken);

        return Result<MyProfileDto>.Success(MyProfileMapping.ToDto(user, profile));
    }
}
