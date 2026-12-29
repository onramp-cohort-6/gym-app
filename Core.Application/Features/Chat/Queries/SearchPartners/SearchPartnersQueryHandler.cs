using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Chat.Contracts;
using Core.Application.Features.Gyms.MyProfile;
using Core.Domain.Gyms;

namespace Core.Application.Features.Chat.Queries.SearchPartners;

/// <summary>
/// Only members whose own switch says they look for a partner are listed, never the caller or someone they already train with.
/// A fixed number of statements per page (candidates, then the requests between the caller and the page); the time filter reads
/// the stored slots, so it scans further batches until the page is full.
/// </summary>
public sealed class SearchPartnersQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IPartnerRepository partnerRepository,
    IGymRepository gymRepository) : IRequestHandler<SearchPartnersQuery, Result<CursorPage<PartnerSearchRowDto>>>
{
    private const int MaxBatches = 20;

    public async Task<Result<CursorPage<PartnerSearchRowDto>>> Handle(SearchPartnersQuery request, CancellationToken cancellationToken)
    {
        var access = await MyGymMembership.GetAsync(callerContextService, membershipRepository, cancellationToken);
        if (!access.IsSuccess)
            return Result<CursorPage<PartnerSearchRowDto>>.Failure(access.Error);
        var membership = access.Value!;

        var take = CursorPage<PartnerSearchRowDto>.ClampTake(request.Take);
        var search = string.IsNullOrWhiteSpace(request.Search) ? null : request.Search.Trim();
        var goal = string.IsNullOrWhiteSpace(request.Goal) ? null : request.Goal.Trim();
        var level = MyProfileMapping.ToStored(request.Level);

        (DateTimeOffset, Guid)? before = null;
        if (!string.IsNullOrEmpty(request.Cursor) && CursorCodec.TryDecode(request.Cursor, out var at, out var id))
            before = (at, id);

        // Without a time filter one batch of take + 1 is enough; with one, later batches fill the page.
        var batchSize = request.Time is null ? take + 1 : 100;
        var matches = new List<(PartnerCandidateRow Row, IReadOnlyList<Gyms.Contracts.PreferredTimeSlot> Slots)>();

        for (var batch = 0; batch < MaxBatches && matches.Count <= take; batch++)
        {
            var rows = await partnerRepository.ListCandidatesAsync(
                membership.WorkspaceId, membership.UserId, search, goal, level, before, batchSize, cancellationToken);

            foreach (var row in rows)
            {
                var slots = PartnerMapping.Slots(row.PreferredTimes);
                if (request.Time is { } time && !PartnerMapping.FitsTime(slots, time))
                    continue;
                matches.Add((row, slots));
                if (matches.Count > take)
                    break;
            }

            if (rows.Count < batchSize)
                break;
            before = (rows[^1].JoinedAt, rows[^1].UserId);
        }

        var page = matches.Take(take).ToList();
        var next = matches.Count > take ? CursorCodec.Encode(page[^1].Row.JoinedAt, page[^1].Row.UserId) : null;

        var settings = await gymRepository.GetSettingsAsync(membership.WorkspaceId, cancellationToken);
        var waitDays = settings?.DeclineWaitDays ?? GymSettings.DefaultDeclineWaitDays;
        var links = page.Count == 0
            ? []
            : await partnerRepository.GetLinksAsync(membership.UserId, page.Select(p => p.Row.UserId).ToList(), cancellationToken);

        var now = DateTimeOffset.UtcNow;
        var items = page.Select(p => PartnerMapping.ToRow(
            p.Row, p.Slots,
            links.Where(l => l.RequesterUserId == p.Row.UserId || l.TargetUserId == p.Row.UserId).ToList(),
            waitDays, now)).ToList();

        return Result<CursorPage<PartnerSearchRowDto>>.Success(new CursorPage<PartnerSearchRowDto>(items, next));
    }
}
