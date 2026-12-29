using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Chat.Contracts;
using Core.Application.Features.Gyms.MyProfile;
using Core.Domain.Chat;

namespace Core.Application.Features.Chat.Commands.CancelPartnerRequest;

/// <summary>
/// The sender withdraws a request that is still waiting. A cancel does not start a decline wait. Someone else's request is 404;
/// one already answered, cancelled or past its expiry is 409.
/// </summary>
public sealed class CancelPartnerRequestCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IPartnerRepository partnerRepository,
    IActivityLogService activityLog) : IRequestHandler<CancelPartnerRequestCommand, Result<PartnerRequestStateDto>>
{
    public async Task<Result<PartnerRequestStateDto>> Handle(CancelPartnerRequestCommand command, CancellationToken cancellationToken)
    {
        var access = await MyGymMembership.GetAsync(callerContextService, membershipRepository, cancellationToken);
        if (!access.IsSuccess)
            return Result<PartnerRequestStateDto>.Failure(access.Error);
        var me = access.Value!;

        var request = await partnerRepository.GetRequestAsync(command.Id, cancellationToken);
        if (request is null || request.RequesterUserId != me.UserId)
            return Result<PartnerRequestStateDto>.Failure(PartnerErrors.RequestNotFound);

        var now = DateTimeOffset.UtcNow;
        if (!await partnerRepository.TryAnswerAsync(request.Id, TrainTogetherStatus.Cancelled, now, cancellationToken))
        {
            await partnerRepository.MarkExpiredAsync(request.Id, now, cancellationToken);
            return Result<PartnerRequestStateDto>.Failure(PartnerErrors.RequestNotPending);
        }

        await activityLog.LogAsync(me.UserId, me.WorkspaceId, "PartnerRequest", request.Id, "Cancelled", cancellationToken: cancellationToken);
        return Result<PartnerRequestStateDto>.Success(new PartnerRequestStateDto(request.Id, PartnerRequestStatus.Cancelled));
    }
}
