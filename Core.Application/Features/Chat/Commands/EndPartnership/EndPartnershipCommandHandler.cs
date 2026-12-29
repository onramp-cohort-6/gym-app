using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Chat.Contracts;
using Core.Application.Features.Gyms.MyProfile;

namespace Core.Application.Features.Chat.Commands.EndPartnership;

/// <summary>
/// Either partner ends the partnership alone. Someone else's partnership (or another gym's id) is 404; one already ended is 409. The
/// partnership and its chat change in one transaction: the chat becomes read-only and keeps its history.
/// </summary>
public sealed class EndPartnershipCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IPartnerRepository partnerRepository,
    IActivityLogService activityLog) : IRequestHandler<EndPartnershipCommand, Result<PartnershipEndedDto>>
{
    public async Task<Result<PartnershipEndedDto>> Handle(EndPartnershipCommand command, CancellationToken cancellationToken)
    {
        var access = await MyGymMembership.GetAsync(callerContextService, membershipRepository, cancellationToken);
        if (!access.IsSuccess)
            return Result<PartnershipEndedDto>.Failure(access.Error);
        var me = access.Value!;

        var partnership = await partnerRepository.GetPartnershipAsync(command.Id, cancellationToken);
        if (partnership is null || (partnership.UserAId != me.UserId && partnership.UserBId != me.UserId))
            return Result<PartnershipEndedDto>.Failure(PartnerErrors.PartnershipNotFound);

        var now = DateTimeOffset.UtcNow;
        if (!await partnerRepository.TryEndAsync(partnership, me.UserId, now, cancellationToken))
            return Result<PartnershipEndedDto>.Failure(PartnerErrors.AlreadyEnded);

        await activityLog.LogAsync(me.UserId, me.WorkspaceId, "Partnership", partnership.Id, "Ended", cancellationToken: cancellationToken);
        return Result<PartnershipEndedDto>.Success(new PartnershipEndedDto(partnership.Id, PartnershipStatus.Ended, now));
    }
}
