using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Chat.Contracts;
using Core.Application.Features.Gyms.MyProfile;
using Core.Domain.Chat;
using Core.Domain.Gyms;

namespace Core.Application.Features.Chat.Queries.ListPartnerRequests;

/// <summary>
/// Every status, newest first. A Pending request past its expiry reads as Expired (nothing is written). An outgoing declined
/// request carries the day I can ask again while the decline wait runs, counted from my latest decline by that member.
/// </summary>
public sealed class ListPartnerRequestsQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IPartnerRepository partnerRepository,
    IGymRepository gymRepository) : IRequestHandler<ListPartnerRequestsQuery, Result<CursorPage<PartnerRequestDto>>>
{
    public async Task<Result<CursorPage<PartnerRequestDto>>> Handle(ListPartnerRequestsQuery request, CancellationToken cancellationToken)
    {
        var access = await MyGymMembership.GetAsync(callerContextService, membershipRepository, cancellationToken);
        if (!access.IsSuccess)
            return Result<CursorPage<PartnerRequestDto>>.Failure(access.Error);
        var membership = access.Value!;

        var take = CursorPage<PartnerRequestDto>.ClampTake(request.Take);
        (DateTimeOffset, Guid)? before = null;
        if (!string.IsNullOrEmpty(request.Cursor) && CursorCodec.TryDecode(request.Cursor, out var at, out var id))
            before = (at, id);

        var now = DateTimeOffset.UtcNow;
        var outgoing = request.Direction == PartnerRequestDirection.Outgoing;
        var rows = await partnerRepository.ListRequestsAsync(
            membership.WorkspaceId, membership.UserId, outgoing, now, before, take + 1, cancellationToken);
        var page = rows.Take(take).ToList();
        var next = rows.Count > take ? CursorCodec.Encode(page[^1].CreatedAt, page[^1].Id) : null;

        var settings = await gymRepository.GetSettingsAsync(membership.WorkspaceId, cancellationToken);
        var waitDays = settings?.DeclineWaitDays ?? GymSettings.DefaultDeclineWaitDays;

        var items = page.Select(r => new PartnerRequestDto(
            r.Id, r.OtherUserId, PartnerMapping.DisplayName(r.FirstName, r.LastName, r.Username), r.AvatarUrl, r.Message,
            r.SuggestedTime,
            r.Status == TrainTogetherStatus.Pending && r.ExpiresAt <= now
                ? PartnerRequestStatus.Expired
                : Enum.Parse<PartnerRequestStatus>(r.Status.ToString()),
            r.CreatedAt, r.ExpiresAt,
            outgoing && r.Status == TrainTogetherStatus.Declined ? PartnerMapping.WaitEndsAt(r.LastDeclinedAt, waitDays, now) : null)).ToList();

        return Result<CursorPage<PartnerRequestDto>>.Success(new CursorPage<PartnerRequestDto>(items, next));
    }
}
