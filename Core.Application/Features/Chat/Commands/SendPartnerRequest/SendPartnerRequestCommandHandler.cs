using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Chat.Contracts;
using Core.Application.Features.Gyms.MyProfile;
using Core.Domain.Chat;
using Core.Domain.Gyms;

namespace Core.Application.Features.Chat.Commands.SendPartnerRequest;

/// <summary>
/// Checks, in this order: not myself (422), the target is an active member of my gym (404) and looks for a partner (409), we do not
/// already train together (409), no request is waiting either way (409), no decline wait is running (409). A request whose expiry has
/// passed no longer blocks and is marked Expired in the same save. Accepting and declining come with #195.
/// </summary>
public sealed class SendPartnerRequestCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IPartnerRepository partnerRepository,
    IGymRepository gymRepository,
    IActivityLogService activityLog) : IRequestHandler<SendPartnerRequestCommand, Result<PartnerRequestCreatedDto>>
{
    public async Task<Result<PartnerRequestCreatedDto>> Handle(SendPartnerRequestCommand request, CancellationToken cancellationToken)
    {
        var access = await MyGymMembership.GetAsync(callerContextService, membershipRepository, cancellationToken);
        if (!access.IsSuccess)
            return Result<PartnerRequestCreatedDto>.Failure(access.Error);
        var me = access.Value!;
        var body = request.Request;

        if (body.TargetUserId == me.UserId)
            return Result<PartnerRequestCreatedDto>.Failure(PartnerErrors.SelfRequest);

        var target = await partnerRepository.GetTargetAsync(me.WorkspaceId, body.TargetUserId, cancellationToken);
        if (target is null)
            return Result<PartnerRequestCreatedDto>.Failure(PartnerErrors.MemberNotFound);
        if (!target.LookingForPartner)
            return Result<PartnerRequestCreatedDto>.Failure(PartnerErrors.NotLooking);

        if (await partnerRepository.HasActivePartnershipAsync(me.UserId, target.UserId, cancellationToken))
            return Result<PartnerRequestCreatedDto>.Failure(PartnerErrors.AlreadyPartners);

        var now = DateTimeOffset.UtcNow;
        var pending = await partnerRepository.GetPendingBetweenAsync(me.UserId, target.UserId, cancellationToken);
        if (pending.Any(r => r.IsOpenAt(now)))
            return Result<PartnerRequestCreatedDto>.Failure(PartnerErrors.RequestPending);
        foreach (var stale in pending)
            stale.Status = TrainTogetherStatus.Expired;

        var settings = await gymRepository.GetSettingsAsync(me.WorkspaceId, cancellationToken);
        var waitDays = settings?.DeclineWaitDays ?? GymSettings.DefaultDeclineWaitDays;
        var expiryDays = settings?.PartnerRequestExpiryDays ?? GymSettings.DefaultPartnerRequestExpiryDays;

        var declinedAt = await partnerRepository.GetLastDeclinedAtAsync(me.UserId, target.UserId, cancellationToken);
        if (PartnerMapping.WaitEndsAt(declinedAt, waitDays, now) is { } canRequestFrom)
            return Result<PartnerRequestCreatedDto>.Failure(PartnerErrors.DeclineWaitActive(canRequestFrom));

        var message = string.IsNullOrWhiteSpace(body.Message) ? null : body.Message.Trim();
        var created = new TrainTogetherRequest
        {
            Id = Guid.NewGuid(),
            WorkspaceId = me.WorkspaceId,
            RequesterUserId = me.UserId,
            TargetUserId = target.UserId,
            Message = message,
            SuggestedTime = body.SuggestedTime,
            Status = TrainTogetherStatus.Pending,
            ExpiresAt = now.AddDays(expiryDays),
        };
        partnerRepository.Add(created);

        if (!await partnerRepository.TrySaveRequestAsync(cancellationToken))
            return Result<PartnerRequestCreatedDto>.Failure(PartnerErrors.RequestPending);

        await activityLog.LogAsync(me.UserId, me.WorkspaceId, "PartnerRequest", created.Id, "Created", cancellationToken: cancellationToken);
        return Result<PartnerRequestCreatedDto>.Success(new PartnerRequestCreatedDto(created.Id, PartnerRequestStatus.Pending, created.ExpiresAt));
    }
}
