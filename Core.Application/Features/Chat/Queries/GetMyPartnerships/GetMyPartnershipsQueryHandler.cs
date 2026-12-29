using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Chat.Contracts;
using Core.Application.Features.Gyms.Contracts;
using Core.Application.Features.Gyms.MyProfile;

namespace Core.Application.Features.Chat.Queries.GetMyPartnerships;

/// <summary>My partnerships, active ones first and then ended ones, newest first. Each carries the other person and its chat.</summary>
public sealed class GetMyPartnershipsQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IPartnerRepository partnerRepository) : IRequestHandler<GetMyPartnershipsQuery, Result<ListResponse<PartnershipDto>>>
{
    public async Task<Result<ListResponse<PartnershipDto>>> Handle(GetMyPartnershipsQuery query, CancellationToken cancellationToken)
    {
        var access = await MyGymMembership.GetAsync(callerContextService, membershipRepository, cancellationToken);
        if (!access.IsSuccess)
            return Result<ListResponse<PartnershipDto>>.Failure(access.Error);

        var rows = await partnerRepository.ListPartnershipsAsync(access.Value!.UserId, cancellationToken);
        var items = rows.Select(r => new PartnershipDto(
            r.Id,
            new MemberRef(r.PartnerUserId, PartnerMapping.DisplayName(r.FirstName, r.LastName, r.Username), r.AvatarUrl),
            r.Status == Core.Domain.Chat.PartnershipState.Active ? PartnershipStatus.Active : PartnershipStatus.Ended,
            r.StartedAt, r.EndedAt, r.ConversationId)).ToList();
        return Result<ListResponse<PartnershipDto>>.Success(new ListResponse<PartnershipDto>(items));
    }
}
