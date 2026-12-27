using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Chat.Contracts;
using Core.Application.Features.Gyms.MyProfile;

namespace Core.Application.Features.Chat.Queries.GetUnreadCount;

/// <summary>General is made for the member first (like the list), so its messages count even before they ever opened it.</summary>
public sealed class GetUnreadCountQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IChatRepository chatRepository) : IRequestHandler<GetUnreadCountQuery, Result<UnreadCountDto>>
{
    public async Task<Result<UnreadCountDto>> Handle(GetUnreadCountQuery request, CancellationToken cancellationToken)
    {
        var access = await MyGymMembership.GetAsync(callerContextService, membershipRepository, cancellationToken);
        if (!access.IsSuccess)
            return Result<UnreadCountDto>.Failure(access.Error);

        var membership = access.Value!;
        var general = await chatRepository.GetOrCreateGeneralAsync(membership.WorkspaceId, cancellationToken);
        await chatRepository.GetOrCreateParticipantAsync(general.Id, membership.WorkspaceId, membership.UserId, DateTimeOffset.UtcNow, cancellationToken);

        var total = await chatRepository.CountUnreadAsync(membership.UserId, ChatMapping.ActiveSince(membership), cancellationToken);
        return Result<UnreadCountDto>.Success(new UnreadCountDto(total));
    }
}
