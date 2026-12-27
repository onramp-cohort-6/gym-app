using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Chat.Contracts;
using Core.Application.Features.Gyms.Contracts;
using Core.Application.Features.Gyms.MyProfile;

namespace Core.Application.Features.Chat.Queries.GetConversations;

/// <summary>
/// General is made on first use and shown on the first page (never when only Direct is asked, and it does not count in
/// <c>take</c>). A fixed number of statements however many chats there are: General rows, one for the direct page with unread
/// and activity, one for the last messages, one for the partners.
/// </summary>
public sealed class GetConversationsQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IChatRepository chatRepository) : IRequestHandler<GetConversationsQuery, Result<CursorPage<ConversationListItemDto>>>
{
    public async Task<Result<CursorPage<ConversationListItemDto>>> Handle(GetConversationsQuery request, CancellationToken cancellationToken)
    {
        var access = await MyGymMembership.GetAsync(callerContextService, membershipRepository, cancellationToken);
        if (!access.IsSuccess)
            return Result<CursorPage<ConversationListItemDto>>.Failure(access.Error);

        var membership = access.Value!;
        var activeSince = ChatMapping.ActiveSince(membership);
        var firstPage = string.IsNullOrEmpty(request.Cursor);
        var take = CursorPage<ConversationListItemDto>.ClampTake(request.Take);

        var rows = new List<ChatListRow>();

        if (firstPage && request.Type != ConversationType.Direct)
        {
            var general = await chatRepository.GetOrCreateGeneralAsync(membership.WorkspaceId, cancellationToken);
            await chatRepository.GetOrCreateParticipantAsync(general.Id, membership.WorkspaceId, membership.UserId, DateTimeOffset.UtcNow, cancellationToken);
            var row = await chatRepository.GetGeneralRowAsync(general.Id, membership.UserId, activeSince, cancellationToken);
            if (row is not null)
                rows.Add(row);
        }

        var next = (string?)null;
        if (request.Type != ConversationType.General)
        {
            (DateTimeOffset At, Guid Id)? before = null;
            if (!firstPage && CursorCodec.TryDecode(request.Cursor!, out var at, out var id))
                before = (at, id);

            var direct = await chatRepository.ListDirectAsync(membership.UserId, activeSince, before, take + 1, cancellationToken);
            var page = direct.Take(take).ToList();
            if (direct.Count > take)
                next = CursorCodec.Encode(page[^1].LastActivityAt, page[^1].Id);
            rows.AddRange(page);
        }

        var ids = rows.Select(r => r.Id).ToList();
        var lastMessages = (await chatRepository.GetLastMessagesAsync(ids, cancellationToken)).ToDictionary(x => x.ConversationId, x => x.Message);
        var directIds = rows.Where(r => r.Type == Domain.Chat.ConversationType.Direct).Select(r => r.Id).ToList();
        var partners = directIds.Count == 0
            ? new Dictionary<Guid, ChatPartnerRow>()
            : (await chatRepository.GetPartnersAsync(membership.UserId, directIds, cancellationToken)).GroupBy(p => p.ConversationId).ToDictionary(g => g.Key, g => g.First());

        var items = rows.Select(r => ChatMapping.ToListItem(r, lastMessages.GetValueOrDefault(r.Id), partners.GetValueOrDefault(r.Id))).ToList();
        return Result<CursorPage<ConversationListItemDto>>.Success(new CursorPage<ConversationListItemDto>(items, next));
    }
}
