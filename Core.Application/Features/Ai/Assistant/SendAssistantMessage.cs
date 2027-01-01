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
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Core.Application.Features.Ai.Assistant;

/// <summary><c>POST /assistant/conversations/{id}/messages</c>: ask a question; the answer comes back in the same response.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymAiAssistant)]
public sealed record SendAssistantMessageCommand(Guid ConversationId, string Content) : ICommand<AssistantReplyDto>;

public sealed class SendAssistantMessageCommandValidator : AbstractValidator<SendAssistantMessageCommand>
{
    public SendAssistantMessageCommandValidator()
    {
        RuleFor(x => x.Content).NotEmpty().MaximumLength(AssistantAnswering.MessageMaxLength);
    }
}

/// <summary>
/// Rewrites the question to stand alone, searches this gym's knowledge base (vector and words, fused by rank), asks the model to
/// answer from the retrieved sources only and cite them, and keeps only citations that point into the retrieved set. Nothing
/// is saved unless the whole answer succeeded, so a provider failure leaves the conversation as it was. Every model call is
/// logged with its cost, also a failed one.
/// </summary>
public sealed class SendAssistantMessageCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IAssistantRepository repository,
    IKnowledgeSearch search,
    IChatModelClient chat,
    IAiUsageWriter usage,
    ILogger<SendAssistantMessageCommandHandler> logger)
    : IRequestHandler<SendAssistantMessageCommand, Result<AssistantReplyDto>>
{
    public async Task<Result<AssistantReplyDto>> Handle(SendAssistantMessageCommand request, CancellationToken cancellationToken)
    {
        var access = await MyGymMembership.GetAsync(callerContextService, membershipRepository, cancellationToken);
        if (!access.IsSuccess)
            return Result<AssistantReplyDto>.Failure(access.Error);
        var gymId = access.Value!.WorkspaceId;
        var me = access.Value.UserId;

        var conversation = await repository.FindConversationAsync(request.ConversationId, me, cancellationToken);
        if (conversation is null)
            return Result<AssistantReplyDto>.Failure(AssistantErrors.ConversationNotFound);

        // The kill switch of a missing model is the same answer as a provider that is down.
        if (!chat.IsAvailable)
            return Result<AssistantReplyDto>.Failure(AssistantErrors.Unavailable);

        var question = request.Content.Trim();
        var asked = DateTimeOffset.UtcNow;
        var history = await repository.ListRecentMessagesAsync(conversation.Id, AssistantAnswering.HistoryMessages, cancellationToken);

        // 1. A follow-up such as "and on Fridays?" cannot be searched as it stands.
        var searchText = question;
        if (history.Count > 0)
        {
            var rewrite = await CallAsync(gymId, me, AssistantAnswering.RewriteRequest(history, question), cancellationToken);
            // A failed rewrite is not fatal: the question itself is searched, and the answer call decides if the model is up.
            if (rewrite.IsSuccess && !string.IsNullOrWhiteSpace(rewrite.Content))
                searchText = rewrite.Content.Trim();
        }

        // 2. Hybrid search (it logs its own embedding call), then fuse the vector and the word ranking.
        var found = await search.SearchAsync(searchText, AssistantAnswering.CandidateCount, cancellationToken);
        if (!found.IsSuccess)
        {
            logger.LogWarning("Assistant search failed for gym {WorkspaceId}: {Code}", gymId, found.Error.Code);
            return Result<AssistantReplyDto>.Failure(AssistantErrors.Unavailable);
        }

        var sources = AssistantAnswering.Fuse(found.Value!);
        var questionId = Guid.NewGuid();
        var answerId = Guid.NewGuid();

        string answerText;
        IReadOnlyList<int> cited = [];
        decimal? topScore = null;
        string? model = null;
        int? promptTokens = null, completionTokens = null;

        if (sources.Count == 0)
        {
            answerText = AssistantAnswering.NoSourcesAnswer;
        }
        else
        {
            var response = await CallAsync(gymId, me, AssistantAnswering.AnswerRequest(history, question, sources), cancellationToken);
            if (!response.IsSuccess)
                return Result<AssistantReplyDto>.Failure(
                    response.Failure == ChatFailure.RateLimited ? AssistantErrors.RateLimited : AssistantErrors.Unavailable);
            if (string.IsNullOrWhiteSpace(response.Content))
                return Result<AssistantReplyDto>.Failure(AssistantErrors.Unavailable);

            var checkedAnswer = AssistantAnswering.CheckCitations(response.Content, sources.Count);
            if (checkedAnswer.Rejected > 0)
                logger.LogWarning("Dropped {Count} citation(s) outside the retrieved set of gym {WorkspaceId}", checkedAnswer.Rejected, gymId);

            answerText = checkedAnswer.Text;
            cited = checkedAnswer.Cited;
            // The best similarity among the sources the answer really cites; null when it cites none (low confidence).
            topScore = cited.Count == 0 ? null : (decimal)cited.Max(rank => sources[rank - 1].VectorScore);
            model = chat.Model;
            promptTokens = response.PromptTokens;
            completionTokens = response.CompletionTokens;
        }

        var answered = DateTimeOffset.UtcNow;
        var userMessage = new AssistantMessage
        {
            Id = questionId, WorkspaceId = gymId, ConversationId = conversation.Id, Role = AssistantMessageRole.User,
            Content = question, CreatedAt = asked,
        };
        var assistantMessage = new AssistantMessage
        {
            Id = answerId, WorkspaceId = gymId, ConversationId = conversation.Id, Role = AssistantMessageRole.Assistant,
            Content = answerText, TopScore = topScore, Model = model, PromptTokens = promptTokens,
            CompletionTokens = completionTokens, CreatedAt = answered > asked ? answered : asked.AddTicks(1),
        };
        var citations = cited.Select(rank => new AssistantCitation
        {
            Id = Guid.NewGuid(), WorkspaceId = gymId, MessageId = answerId, ChunkId = sources[rank - 1].ChunkId, Rank = rank,
            Score = (decimal)sources[rank - 1].Score,
        }).ToList();

        var title = conversation.Title == AssistantAnswering.DefaultTitle ? AssistantAnswering.TitleFrom(question) : null;
        await repository.SaveReplyAsync(conversation.Id, title, userMessage, assistantMessage, citations, cancellationToken);

        var citationRows = await LoadCitationRowsAsync(citations, sources, cancellationToken);
        return Result<AssistantReplyDto>.Success(new AssistantReplyDto(
            questionId,
            AssistantMapping.ToDto(
                new AssistantMessageRow(answerId, AssistantMessageRole.Assistant, answerText, topScore, assistantMessage.CreatedAt),
                citationRows)));
    }

    private async Task<ChatResponse> CallAsync(Guid gymId, Guid userId, ChatRequest request, CancellationToken cancellationToken)
    {
        var watch = Stopwatch.StartNew();
        var response = await chat.CompleteAsync(request, cancellationToken);
        await usage.AddAsync(
            gymId, userId, AiUsageFeature.Assistant, chat.Model, response.PromptTokens, response.CompletionTokens,
            response.CostUsd, (int)watch.ElapsedMilliseconds, response.IsSuccess);
        if (!response.IsSuccess)
            logger.LogWarning("Assistant model call failed for gym {WorkspaceId}: {Error}", gymId, response.Error);
        return response;
    }

    /// <summary>The citations as the answer shows them, from what was just retrieved plus the documents' source types.</summary>
    private async Task<IReadOnlyList<AssistantCitationRow>> LoadCitationRowsAsync(
        IReadOnlyList<AssistantCitation> citations, IReadOnlyList<KnowledgeMatch> sources, CancellationToken cancellationToken)
    {
        if (citations.Count == 0)
            return [];

        var documentIds = citations.Select(c => sources[c.Rank - 1].DocumentId).Distinct().ToList();
        var types = await repository.GetDocumentSourcesAsync(documentIds, cancellationToken);
        return citations.Select(c =>
        {
            var source = sources[c.Rank - 1];
            return new AssistantCitationRow(
                c.MessageId, c.Rank, source.DocumentId, source.Title, types.GetValueOrDefault(source.DocumentId, KnowledgeSource.Text), source.Content);
        }).ToList();
    }
}
