using Core.Application.Common;
using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using Core.Application.Features.Ai.Contracts;
using MediatR;

namespace Core.Application.Features.Ai.Assistant;

/// <summary><c>GET /assistant/escalations/{id}</c>: the escalation, the AI draft and the conversation's recent messages.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymAiAssistant)]
public sealed record GetEscalationQuery(Guid Id) : IQuery<EscalationDto>;

public sealed class GetEscalationQueryHandler(ICallerContextService callerContextService, IAssistantRepository repository)
    : IRequestHandler<GetEscalationQuery, Result<EscalationDto>>
{
    /// <summary>How many of the latest messages staff see, enough to read the context of the question.</summary>
    public const int RecentMessages = 10;

    public async Task<Result<EscalationDto>> Handle(GetEscalationQuery request, CancellationToken cancellationToken)
    {
        var caller = await callerContextService.GetAsync(cancellationToken);
        if (!caller.IsSuccess)
            return Result<EscalationDto>.Failure(caller.Error);

        var row = await repository.GetEscalationForStaffAsync(request.Id, cancellationToken);
        if (row is null)
            return Result<EscalationDto>.Failure(AssistantErrors.EscalationNotFound);

        var messages = await repository.ListRecentMessagesAsync(row.ConversationId, RecentMessages, cancellationToken);
        var citations = await repository.ListCitationsAsync(messages.Select(m => m.Id).ToList(), cancellationToken);
        return Result<EscalationDto>.Success(new EscalationDto(
            row.Id, AssistantMapping.ToContract(row.Status), EscalationMapping.ToContract(row.Reason), EscalationMapping.MemberOf(row),
            row.Question ?? string.Empty, row.CreatedAt, EscalationMapping.AssigneeOf(row), row.AnsweredAt, row.DraftReply,
            messages.Select(m => AssistantMapping.ToDto(m, citations)).ToList()));
    }
}
