using Core.Application.Features.Ai.Contracts;
using Core.Application.Features.Ai.Knowledge;
using Core.Domain.Ai;

namespace Core.Application.Features.Ai.Assistant;

internal static class AssistantMapping
{
    public static AssistantConversationStatus ToContract(AssistantThreadStatus status) => status switch
    {
        AssistantThreadStatus.Escalated => AssistantConversationStatus.Escalated,
        AssistantThreadStatus.Closed => AssistantConversationStatus.Closed,
        _ => AssistantConversationStatus.Open,
    };

    public static EscalationStatus ToContract(EscalationState status) => status switch
    {
        EscalationState.Answered => EscalationStatus.Answered,
        EscalationState.Closed => EscalationStatus.Closed,
        _ => EscalationStatus.Open,
    };

    public static AssistantRole ToContract(AssistantMessageRole role) => role switch
    {
        AssistantMessageRole.Assistant => AssistantRole.Assistant,
        AssistantMessageRole.Staff => AssistantRole.Staff,
        _ => AssistantRole.User,
    };

    public static AssistantMessageDto ToDto(AssistantMessageRow message, IReadOnlyList<AssistantCitationRow> citations)
    {
        var own = citations.Where(c => c.MessageId == message.Id).OrderBy(c => c.Rank)
            .Select(c => new CitationDto(c.Rank, c.DocumentId, c.Title, KnowledgeMapping.ToContract(c.SourceType), AssistantAnswering.Snippet(c.Content)))
            .ToList();

        // Only an answer of the assistant can be doubted; a question or a staff reply cannot.
        var canEscalate = message.Role == AssistantMessageRole.Assistant && AssistantAnswering.IsLowConfidence(message.TopScore, own.Count);
        return new AssistantMessageDto(message.Id, ToContract(message.Role), message.Content, message.CreatedAt, own, canEscalate);
    }
}
