using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Gyms.Contracts;
using Core.Application.Features.Gyms.MyProfile;
using Core.Application.Features.Points.Contracts;
using Core.Domain.Points;
using ExperienceLevel = Core.Application.Features.Gyms.Contracts.ExperienceLevel;

namespace Core.Application.Features.Gyms.Queries.GetMemberProfile;

public sealed class GetMemberProfileQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IMemberProfileRepository memberProfileRepository) : IRequestHandler<GetMemberProfileQuery, Result<MemberProfileDto>>
{
    public async Task<Result<MemberProfileDto>> Handle(GetMemberProfileQuery request, CancellationToken cancellationToken)
    {
        // The caller must be an active member of a gym themselves (a Pending person, a key or a support session is refused).
        var me = await MyGymMembership.GetAsync(callerContextService, workspaceMembershipRepository, cancellationToken);
        if (!me.IsSuccess)
            return Result<MemberProfileDto>.Failure(me.Error);

        var member = await memberProfileRepository.GetPublicAsync(me.Value!.WorkspaceId, request.UserId, cancellationToken);
        if (member is null)
            return Result<MemberProfileDto>.Failure(Error.NotFound("Member.NotFound", "Member not found."));

        var level = PointsCatalog.Levels.FirstOrDefault(l => l.LevelNumber == member.LevelNumber) ?? PointsCatalog.Levels[0];
        return Result<MemberProfileDto>.Success(new MemberProfileDto(
            member.UserId,
            GymMemberMapping.DisplayName(member.FirstName, member.LastName, member.Username),
            member.AvatarUrl,
            member.Bio,
            member.Goals,
            member.ExperienceLevel is { } experience ? Enum.Parse<ExperienceLevel>(experience.ToString()) : null,
            MyProfileMapping.ReadSlots(member.PreferredTimes),
            member.LookingForPartner,
            new LevelDto(level.LevelNumber, level.Name, level.MinLifetimePoints),
            member.Badges.Select(b => new EarnedBadgeDto(b.Code, b.Name, b.IconKey, b.AwardedAt)).ToList(),
            IsPartner: false,
            ConversationId: null));
    }
}
