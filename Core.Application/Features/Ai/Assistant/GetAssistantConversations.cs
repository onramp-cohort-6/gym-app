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

/// <summary><c>GET /assistant/conversations</c>: my conversations, latest activity first (cursor page).</summary>
[RequiresFeature(FeatureRegistry.Keys.GymAiAssistant)]
public sealed record GetAssistantConversationsQuery(string? Cursor, int? Take) : IQuery<CursorPage<AssistantConversationRowDto>>;

public sealed class GetAssistantConversationsQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IAssistantRepository repository)
    : IRequestHandler<GetAssistantConversationsQuery, Result<CursorPage<AssistantConversationRowDto>>>
{
    public async Task<Result<CursorPage<AssistantConversationRowDto>>> Handle(
        GetAssistantConversationsQuery request, CancellationToken cancellationToken)
    {
        var access = await MyGymMembership.GetAsync(callerContextService, membershipRepository, cancellationToken);
        if (!access.IsSuccess)
            return Result<CursorPage<AssistantConversationRowDto>>.Failure(access.Error);

        AssistantCursor? after = null;
        if (!string.IsNullOrEmpty(request.Cursor) && CursorCodec.TryDecode(request.Cursor, out var at, out var id))
            after = new AssistantCursor(at, id);

        var take = CursorPage<AssistantConversationRowDto>.ClampTake(request.Take);
        var rows = await repository.ListConversationsAsync(access.Value!.UserId, after, take + 1, cancellationToken);

        var page = rows.Take(take).ToList();
        var next = rows.Count > take ? CursorCodec.Encode(page[^1].Activity, page[^1].Id) : null;
        return Result<CursorPage<AssistantConversationRowDto>>.Success(new CursorPage<AssistantConversationRowDto>(
            page.Select(r => new AssistantConversationRowDto(
                r.Id, r.Title, AssistantMapping.ToContract(r.Status), r.Activity, r.LastMessagePreview)).ToList(),
            next));
    }
}

public sealed class GetAssistantConversationsQueryValidator : AbstractValidator<GetAssistantConversationsQuery>
{
    public GetAssistantConversationsQueryValidator()
    {
        RuleFor(x => x.Cursor)
            .Must(cursor => string.IsNullOrEmpty(cursor) || CursorCodec.TryDecode(cursor, out _, out _))
            .WithMessage("The cursor is not valid.");
    }
}
