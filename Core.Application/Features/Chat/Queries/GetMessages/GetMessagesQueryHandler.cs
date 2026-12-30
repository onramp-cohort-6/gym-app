using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Chat.Contracts;

namespace Core.Application.Features.Chat.Queries.GetMessages;

public sealed class GetMessagesQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IChatRepository chatRepository,
    IMediaStorage mediaStorage) : IRequestHandler<GetMessagesQuery, Result<CursorPage<ChatMessageDto>>>
{
    public async Task<Result<CursorPage<ChatMessageDto>>> Handle(GetMessagesQuery request, CancellationToken cancellationToken)
    {
        var scope = await ChatAccess.ResolveAsync(callerContextService, membershipRepository, chatRepository, request.Id, cancellationToken);
        if (!scope.IsSuccess)
            return Result<CursorPage<ChatMessageDto>>.Failure(scope.Error);

        (DateTimeOffset SentAt, Guid Id)? before = null;
        if (!string.IsNullOrEmpty(request.Cursor) && CursorCodec.TryDecode(request.Cursor, out var sentAt, out var id))
            before = (sentAt, id);

        var take = CursorPage<ChatMessageDto>.ClampTake(request.Take);
        var rows = await chatRepository.ListMessagesAsync(request.Id, before, take + 1, cancellationToken);

        var page = rows.Take(take).ToList();
        var next = rows.Count > take ? CursorCodec.Encode(page[^1].SentAt, page[^1].Id) : null;
        var stories = await ChatMapping.LoadStoriesAsync(chatRepository, mediaStorage, page, cancellationToken);
        return Result<CursorPage<ChatMessageDto>>.Success(new CursorPage<ChatMessageDto>([.. page.Select(r => ChatMapping.ToDto(r, stories))], next));
    }
}
