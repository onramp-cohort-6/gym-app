using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Chat.Contracts;
using Core.Application.Features.Gyms.MyProfile;
using Core.Domain.Chat;

namespace Core.Application.Features.Chat.Commands.DeclinePartnerRequest;

/// <summary>
/// The receiver declines. Another member's request, or one that is not yours to answer, is 404; one already answered, cancelled or
/// past its expiry is 409. The sender is not told; they only see the wait (<c>canRequestFrom</c>) when they try again.
/// </summary>
public sealed class DeclinePartnerRequestCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IPartnerRepository partnerRepository,
    IActivityLogService activityLog) : IRequestHandler<DeclinePartnerRequestCommand, Result<PartnerRequestStateDto>>
{
    public async Task<Result<PartnerRequestStateDto>> Handle(DeclinePartnerRequestCommand command, CancellationToken cancellationToken)
    {
        var access = await MyGymMembership.GetAsync(callerContextService, membershipRepository, cancellationToken);
        if (!access.IsSuccess)
            return Result<PartnerRequestStateDto>.Failure(access.Error);
        var me = access.Value!;

        var request = await partnerRepository.GetRequestAsync(command.Id, cancellationToken);
        if (request is null || request.TargetUserId != me.UserId)
            return Result<PartnerRequestStateDto>.Failure(PartnerErrors.RequestNotFound);

        var now = DateTimeOffset.UtcNow;
        if (!await partnerRepository.TryAnswerAsync(request.Id, TrainTogetherStatus.Declined, now, cancellationToken))
        {
            await partnerRepository.MarkExpiredAsync(request.Id, now, cancellationToken);
            return Result<PartnerRequestStateDto>.Failure(PartnerErrors.RequestNotPending);
        }

        await activityLog.LogAsync(me.UserId, me.WorkspaceId, "PartnerRequest", request.Id, "Declined", cancellationToken: cancellationToken);
        return Result<PartnerRequestStateDto>.Success(new PartnerRequestStateDto(request.Id, PartnerRequestStatus.Declined));
    }
}
