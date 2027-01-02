using System.Diagnostics;
using Core.Application.Common;
using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Ai.Chat;
using Core.Application.Features.Ai.Contracts;
using Core.Application.Features.Ai.Knowledge;
using Core.Application.Features.Gyms.MyProfile;
using Core.Domain.Ai;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Core.Application.Features.Ai.Assistant;

/// <summary><c>POST /assistant/conversations/{id}/escalations</c>: the member sends a question of the conversation to staff.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymAiAssistant)]
public sealed record EscalateAssistantQuestionCommand(Guid ConversationId, Guid MessageId) : ICommand<EscalationCreatedDto>;

/// <summary>
/// Saves the escalation (one open per conversation), then makes the draft reply for staff. The draft is best effort: a model that
/// is down, no model set up, or a failed search leaves the escalation without a draft and never fails the member's request.
/// </summary>
public sealed class EscalateAssistantQuestionCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IAssistantRepository repository,
    IKnowledgeSearch search,
    IChatModelClient chat,
    IAiUsageWriter usage,
    IActivityLogService activityLog,
    ILogger<EscalateAssistantQuestionCommandHandler> logger)
    : IRequestHandler<EscalateAssistantQuestionCommand, Result<EscalationCreatedDto>>
{
    public async Task<Result<EscalationCreatedDto>> Handle(EscalateAssistantQuestionCommand request, CancellationToken cancellationToken)
    {
        var access = await MyGymMembership.GetAsync(callerContextService, membershipRepository, cancellationToken);
        if (!access.IsSuccess)
            return Result<EscalationCreatedDto>.Failure(access.Error);
        var gymId = access.Value!.WorkspaceId;
        var me = access.Value.UserId;

        var conversation = await repository.FindConversationAsync(request.ConversationId, me, cancellationToken);
        if (conversation is null)
            return Result<EscalationCreatedDto>.Failure(AssistantErrors.ConversationNotFound);

        var question = await repository.FindQuestionAsync(conversation.Id, request.MessageId, cancellationToken);
        if (question is null)
            return Result<EscalationCreatedDto>.Failure(AssistantErrors.QuestionNotFound);

        // An answer that was doubted by the assistant itself is a low-confidence escalation; anything else is the member's own wish.
        var reason = question.HasAnswer && AssistantAnswering.IsLowConfidence(question.AnswerTopScore)
            ? EscalationCause.LowConfidence
            : EscalationCause.UserAsked;

        var escalation = new EscalationRequest
        {
            Id = Guid.NewGuid(), WorkspaceId = gymId, ConversationId = conversation.Id, RequestedByUserId = me,
            QuestionMessageId = question.Id, Reason = reason, Status = EscalationState.Open,
        };
        if (!await repository.TryAddEscalationAsync(escalation, cancellationToken))
            return Result<EscalationCreatedDto>.Failure(AssistantErrors.EscalationAlreadyOpen);

        // The escalation is saved: nothing below may turn it into an error for the member.
        try
        {
            await activityLog.LogAsync(me, gymId, "Escalation", escalation.Id, "Created", cancellationToken: CancellationToken.None);
            await DraftAsync(escalation.Id, conversation.Id, gymId, me, question, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Escalation {EscalationId} was saved but its log or draft failed", escalation.Id);
        }

        return Result<EscalationCreatedDto>.Success(new EscalationCreatedDto(
            escalation.Id, AssistantMapping.ToContract(EscalationState.Open), EscalationMapping.ToContract(reason), escalation.CreatedAt));
    }

    private async Task DraftAsync(Guid escalationId, Guid conversationId, Guid gymId, Guid memberId, EscalationQuestionRow question, CancellationToken cancellationToken)
    {
        if (!chat.IsAvailable)
            return;

        var history = await repository.ListRecentMessagesAsync(conversationId, AssistantAnswering.HistoryMessages, cancellationToken);
        // The question is in the history already; the prompt adds it once, at the end.
        history = history.Where(m => m.Id != question.Id).ToList();

        var found = await search.SearchAsync(question.Content, AssistantAnswering.CandidateCount, cancellationToken);
        if (!found.IsSuccess)
        {
            logger.LogWarning("Escalation draft search failed for gym {WorkspaceId}: {Code}", gymId, found.Error.Code);
            return;
        }

        var sources = AssistantAnswering.Fuse(found.Value!);
        var watch = Stopwatch.StartNew();
        var response = await chat.CompleteAsync(EscalationDrafting.DraftRequest(history, question.Content, sources), cancellationToken);
        await usage.AddAsync(
            gymId, memberId, AiUsageFeature.Assistant, chat.Model, response.PromptTokens, response.CompletionTokens,
            response.CostUsd, (int)watch.ElapsedMilliseconds, response.IsSuccess);
        if (!response.IsSuccess || string.IsNullOrWhiteSpace(response.Content))
        {
            logger.LogWarning("Escalation draft model call failed for gym {WorkspaceId}: {Error}", gymId, response.Error);
            return;
        }

        var draft = EscalationDrafting.Clean(response.Content);
        if (draft.Length > 0)
            await repository.SetDraftReplyAsync(escalationId, draft, cancellationToken);
    }
}
