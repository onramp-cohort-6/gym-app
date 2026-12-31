using Core.Application.Common;
using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Features.Ai.Contracts;
using Core.Application.Features.Gyms.MyProfile;
using FluentValidation;
using MediatR;

namespace Core.Application.Features.Ai.Assistant;

/// <summary><c>GET /assistant/conversations/{id}/messages</c>: the messages of my conversation, newest first (cursor page).</summary>
[RequiresFeature(FeatureRegistry.Keys.GymAiAssistant)]
public sealed record GetAssistantMessagesQuery(Guid ConversationId, string? Cursor, int? Take) : IQuery<CursorPage<AssistantMessageDto>>;

public sealed class GetAssistantMessagesQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IAssistantRepository repository)
    : IRequestHandler<GetAssistantMessagesQuery, Result<CursorPage<AssistantMessageDto>>>
{
    public async Task<Result<CursorPage<AssistantMessageDto>>> Handle(GetAssistantMessagesQuery request, CancellationToken cancellationToken)
    {
        var access = await MyGymMembership.GetAsync(callerContextService, membershipRepository, cancellationToken);
        if (!access.IsSuccess)
            return Result<CursorPage<AssistantMessageDto>>.Failure(access.Error);

        var conversation = await repository.FindConversationAsync(request.ConversationId, access.Value!.UserId, cancellationToken);
        if (conversation is null)
            return Result<CursorPage<AssistantMessageDto>>.Failure(AssistantErrors.ConversationNotFound);

        AssistantCursor? after = null;
        if (!string.IsNullOrEmpty(request.Cursor) && CursorCodec.TryDecode(request.Cursor, out var at, out var id))
            after = new AssistantCursor(at, id);

        var take = CursorPage<AssistantMessageDto>.ClampTake(request.Take);
        var rows = await repository.ListMessagesAsync(conversation.Id, after, take + 1, cancellationToken);
        var page = rows.Take(take).ToList();
        var citations = await repository.ListCitationsAsync(page.Select(m => m.Id).ToList(), cancellationToken);

        var next = rows.Count > take ? CursorCodec.Encode(page[^1].CreatedAt, page[^1].Id) : null;
        return Result<CursorPage<AssistantMessageDto>>.Success(
            new CursorPage<AssistantMessageDto>(page.Select(m => AssistantMapping.ToDto(m, citations)).ToList(), next));
    }
}

public sealed class GetAssistantMessagesQueryValidator : AbstractValidator<GetAssistantMessagesQuery>
{
    public GetAssistantMessagesQueryValidator()
    {
        RuleFor(x => x.Cursor)
            .Must(cursor => string.IsNullOrEmpty(cursor) || CursorCodec.TryDecode(cursor, out _, out _))
            .WithMessage("The cursor is not valid.");
    }
}
