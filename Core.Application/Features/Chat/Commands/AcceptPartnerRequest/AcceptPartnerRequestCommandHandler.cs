using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Notifications;
using Core.Application.Features.Chat.Contracts;
using Core.Application.Features.Gyms.MyProfile;
using Core.Domain.Notifications;

namespace Core.Application.Features.Chat.Commands.AcceptPartnerRequest;

/// <summary>
/// The receiver accepts. Someone else's request is 404; one already answered, cancelled or past its expiry is 409. The sender must
/// still be an active member of the gym (else 404 <c>Member.NotFound</c>). The partnership, its direct chat and both participants
/// are created in one transaction with the status change, so a parallel decline or cancel cannot leave half of it behind.
/// </summary>
public sealed class AcceptPartnerRequestCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IPartnerRepository partnerRepository,
    IActivityLogService activityLog,
    IGymNotifier notifier,
    ILogger<AcceptPartnerRequestCommandHandler> logger) : IRequestHandler<AcceptPartnerRequestCommand, Result<PartnerRequestAcceptedDto>>
{
    public async Task<Result<PartnerRequestAcceptedDto>> Handle(AcceptPartnerRequestCommand command, CancellationToken cancellationToken)
    {
        var access = await MyGymMembership.GetAsync(callerContextService, membershipRepository, cancellationToken);
        if (!access.IsSuccess)
            return Result<PartnerRequestAcceptedDto>.Failure(access.Error);
        var me = access.Value!;

        var request = await partnerRepository.GetRequestAsync(command.Id, cancellationToken);
        if (request is null || request.TargetUserId != me.UserId)
            return Result<PartnerRequestAcceptedDto>.Failure(PartnerErrors.RequestNotFound);

        var now = DateTimeOffset.UtcNow;
        if (!request.IsOpenAt(now))
        {
            await partnerRepository.MarkExpiredAsync(request.Id, now, cancellationToken);
            return Result<PartnerRequestAcceptedDto>.Failure(PartnerErrors.RequestNotPending);
        }

        var sender = await partnerRepository.GetTargetAsync(me.WorkspaceId, request.RequesterUserId, cancellationToken);
        if (sender is null)
            return Result<PartnerRequestAcceptedDto>.Failure(PartnerErrors.MemberNotFound);

        var partnership = await partnerRepository.TryAcceptAsync(request, now, cancellationToken);
        if (partnership is null)
            return Result<PartnerRequestAcceptedDto>.Failure(PartnerErrors.RequestNotPending);

        await activityLog.LogAsync(me.UserId, me.WorkspaceId, "PartnerRequest", request.Id, "Accepted", cancellationToken: cancellationToken);
        await notifier.TryAsync(new GymNotification(
            me.WorkspaceId, [request.RequesterUserId], NotificationType.Success, "Request accepted",
            "Your train-together request was accepted. You can chat now.", "Partnership", partnership.Id),
            logger, $"Partner request {request.Id} accepted", cancellationToken);

        return Result<PartnerRequestAcceptedDto>.Success(new PartnerRequestAcceptedDto(partnership.Id, partnership.ConversationId));
    }
}
