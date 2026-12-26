using MediatR;
using Core.Application.Common;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Gyms.MyProfile.UpdateMyMemberProfile;

public sealed class UpdateMyMemberProfileCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IUserRepository userRepository,
    IMemberProfileRepository memberProfileRepository) : IRequestHandler<UpdateMyMemberProfileCommand, Result<MyProfileDto>>
{
    public async Task<Result<MyProfileDto>> Handle(UpdateMyMemberProfileCommand request, CancellationToken cancellationToken)
    {
        var membership = await MyGymMembership.GetAsync(callerContextService, workspaceMembershipRepository, cancellationToken);
        if (!membership.IsSuccess)
            return Result<MyProfileDto>.Failure(membership.Error);

        // First, because it saves on its own when the row is missing.
        var profile = await memberProfileRepository.GetOrCreateAsync(
            membership.Value!.Id, membership.Value.WorkspaceId, cancellationToken);

        var user = await userRepository.GetByIdAsync(membership.Value.UserId, cancellationToken);
        if (user is null)
            return Result<MyProfileDto>.Failure(Error.NotFound("User.NotFound", "User not found."));

        user.FirstName = request.FirstName.Trim();
        user.LastName = request.LastName.Trim();
        user.Gender = request.Gender;

        // Rewritten only when the date changes, so an untouched value keeps the format another screen wrote.
        if (request.DateOfBirth != MyProfileMapping.ReadDateOfBirth(user.DateOfBirth))
            user.DateOfBirth = request.DateOfBirth is { } date ? GymFormats.FormatDate(date) : null;

        profile.Bio = Clean(request.Bio);
        profile.Goals = Clean(request.Goals);
        profile.ExperienceLevel = MyProfileMapping.ToStored(request.ExperienceLevel);
        profile.PreferredTimes = MyProfileMapping.WriteSlots(request.PreferredTimes);

        // One context for the user and the profile, so one save covers both.
        await userRepository.SaveChangesAsync(cancellationToken);

        return Result<MyProfileDto>.Success(MyProfileMapping.ToDto(user, profile));
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
