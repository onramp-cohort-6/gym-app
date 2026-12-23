using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Gyms.MyProfile.UpdateMyPreferences;

public sealed class UpdateMyPreferencesCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IUserRepository userRepository,
    IMemberProfileRepository memberProfileRepository) : IRequestHandler<UpdateMyPreferencesCommand, Result<PreferencesDto>>
{
    public async Task<Result<PreferencesDto>> Handle(UpdateMyPreferencesCommand request, CancellationToken cancellationToken)
    {
        var membership = await MyGymMembership.GetAsync(callerContextService, workspaceMembershipRepository, cancellationToken);
        if (!membership.IsSuccess)
            return Result<PreferencesDto>.Failure(membership.Error);

        var profile = await memberProfileRepository.GetOrCreateAsync(
            membership.Value!.Id, membership.Value.WorkspaceId, cancellationToken);

        profile.LookingForPartner = request.LookingForPartner ?? profile.LookingForPartner;
        profile.ShowOnLeaderboard = request.ShowOnLeaderboard ?? profile.ShowOnLeaderboard;
        profile.PushEnabled = request.PushEnabled ?? profile.PushEnabled;
        profile.InAppEnabled = request.InAppEnabled ?? profile.InAppEnabled;

        await userRepository.SaveChangesAsync(cancellationToken);

        return Result<PreferencesDto>.Success(MyProfileMapping.ToPreferences(profile));
    }
}
