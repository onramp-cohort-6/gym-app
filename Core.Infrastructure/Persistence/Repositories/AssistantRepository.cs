using Core.Application.Common.Paging;
using Core.Application.Features.Ai.Assistant;
using Core.Domain.Ai;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Core.Infrastructure.Persistence.Repositories;

/// <inheritdoc />
public sealed class AssistantRepository(CoreDbContext dbContext) : IAssistantRepository
{
    private const int PreviewLength = 100;

    public Task<AssistantConversation?> FindConversationAsync(Guid id, Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.AssistantConversations.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId, cancellationToken);

    public async Task AddConversationAsync(AssistantConversation conversation, CancellationToken cancellationToken = default)
    {
        dbContext.AssistantConversations.Add(conversation);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<AssistantConversationListRow>> ListConversationsAsync(
        Guid userId, AssistantCursor? after, int take, CancellationToken cancellationToken = default)
    {
        var rows = dbContext.AssistantConversations.AsNoTracking()
            .Where(c => c.UserId == userId)
            .Select(c => new
            {
                c.Id,
                c.Title,
                c.Status,
                Activity = dbContext.AssistantMessages.Where(m => m.ConversationId == c.Id)
                    .OrderByDescending(m => m.CreatedAt).Select(m => (DateTimeOffset?)m.CreatedAt).FirstOrDefault() ?? c.CreatedAt,
                Preview = dbContext.AssistantMessages.Where(m => m.ConversationId == c.Id)
                    .OrderByDescending(m => m.CreatedAt).ThenByDescending(m => m.Id)
                    .Select(m => m.Content.Length > PreviewLength ? m.Content.Substring(0, PreviewLength) : m.Content)
                    .FirstOrDefault(),
            });

        if (after is { } cursor)
            rows = rows.Where(r => r.Activity < cursor.At || (r.Activity == cursor.At && r.Id.CompareTo(cursor.Id) < 0));

        return await rows.OrderByDescending(r => r.Activity).ThenByDescending(r => r.Id).Take(take)
            .Select(r => new AssistantConversationListRow(r.Id, r.Title, r.Status, r.Activity, r.Preview))
            .ToListAsync(cancellationToken);
    }

    public Task<AssistantEscalationRow?> GetEscalationAsync(Guid conversationId, CancellationToken cancellationToken = default) =>
        dbContext.EscalationRequests.AsNoTracking()
            .Where(e => e.ConversationId == conversationId)
            .OrderByDescending(e => e.CreatedAt)
            .Select(e => new AssistantEscalationRow(
                e.Id, e.Status,
                dbContext.AssistantMessages.Where(m => m.Id == e.QuestionMessageId).Select(m => m.Content).FirstOrDefault(),
                e.CreatedAt, e.AnsweredAt))
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<List<AssistantMessageRow>> ListMessagesAsync(
        Guid conversationId, AssistantCursor? after, int take, CancellationToken cancellationToken = default)
    {
        var messages = dbContext.AssistantMessages.AsNoTracking().Where(m => m.ConversationId == conversationId);
        if (after is { } cursor)
            messages = messages.Where(m => m.CreatedAt < cursor.At || (m.CreatedAt == cursor.At && m.Id.CompareTo(cursor.Id) < 0));

        return await messages.OrderByDescending(m => m.CreatedAt).ThenByDescending(m => m.Id).Take(take)
            .Select(m => new AssistantMessageRow(m.Id, m.Role, m.Content, m.TopScore, m.CreatedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<List<AssistantMessageRow>> ListRecentMessagesAsync(
        Guid conversationId, int take, CancellationToken cancellationToken = default)
    {
        var rows = await dbContext.AssistantMessages.AsNoTracking().Where(m => m.ConversationId == conversationId)
            .OrderByDescending(m => m.CreatedAt).ThenByDescending(m => m.Id).Take(take)
            .Select(m => new AssistantMessageRow(m.Id, m.Role, m.Content, m.TopScore, m.CreatedAt))
            .ToListAsync(cancellationToken);
        rows.Reverse();
        return rows;
    }

    public async Task<List<AssistantCitationRow>> ListCitationsAsync(
        IReadOnlyCollection<Guid> messageIds, CancellationToken cancellationToken = default)
    {
        if (messageIds.Count == 0)
            return [];

        return await (
            from citation in dbContext.AssistantCitations.AsNoTracking()
            where messageIds.Contains(citation.MessageId)
            join chunk in dbContext.KnowledgeChunks on citation.ChunkId equals chunk.Id
            join document in dbContext.KnowledgeDocuments on chunk.DocumentId equals document.Id
            select new AssistantCitationRow(citation.MessageId, citation.Rank, document.Id, document.Title, document.SourceType, chunk.Content))
            .ToListAsync(cancellationToken);
    }

    public Task<Dictionary<Guid, KnowledgeSource>> GetDocumentSourcesAsync(
        IReadOnlyCollection<Guid> documentIds, CancellationToken cancellationToken = default) =>
        dbContext.KnowledgeDocuments.AsNoTracking().Where(d => documentIds.Contains(d.Id))
            .ToDictionaryAsync(d => d.Id, d => d.SourceType, cancellationToken);

    public async Task SaveReplyAsync(
        Guid conversationId, string? newTitle, AssistantMessage question, AssistantMessage answer,
        IReadOnlyList<AssistantCitation> citations, CancellationToken cancellationToken = default)
    {
        dbContext.AssistantMessages.AddRange(question, answer);
        dbContext.AssistantCitations.AddRange(citations);
        if (newTitle is not null)
        {
            var conversation = await dbContext.AssistantConversations.FirstAsync(c => c.Id == conversationId, cancellationToken);
            conversation.Title = newTitle;
        }

        // One SaveChanges is one transaction: the question, the answer and its citations exist together or not at all.
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<EscalationQuestionRow?> FindQuestionAsync(
        Guid conversationId, Guid messageId, CancellationToken cancellationToken = default)
    {
        var question = await dbContext.AssistantMessages.AsNoTracking()
            .Where(m => m.Id == messageId && m.ConversationId == conversationId && m.Role == AssistantMessageRole.User)
            .Select(m => new { m.Id, m.Content, m.CreatedAt })
            .FirstOrDefaultAsync(cancellationToken);
        if (question is null)
            return null;

        // The answer is the assistant message right after the question.
        var answer = await dbContext.AssistantMessages.AsNoTracking()
            .Where(m => m.ConversationId == conversationId && m.Role == AssistantMessageRole.Assistant && m.CreatedAt >= question.CreatedAt)
            .OrderBy(m => m.CreatedAt).ThenBy(m => m.Id)
            .Select(m => new { m.TopScore })
            .FirstOrDefaultAsync(cancellationToken);
        return new EscalationQuestionRow(question.Id, question.Content, answer is not null, answer?.TopScore);
    }

    public async Task<bool> TryAddEscalationAsync(EscalationRequest escalation, CancellationToken cancellationToken = default)
    {
        var conversation = await dbContext.AssistantConversations.FirstAsync(c => c.Id == escalation.ConversationId, cancellationToken);
        conversation.Status = AssistantThreadStatus.Escalated;
        dbContext.EscalationRequests.Add(escalation);
        try
        {
            // One SaveChanges is one transaction: the escalation and the conversation state change together.
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            dbContext.ChangeTracker.Clear();
            return false;
        }
    }

    public Task SetDraftReplyAsync(Guid escalationId, string draft, CancellationToken cancellationToken = default) =>
        dbContext.EscalationRequests
            .Where(e => e.Id == escalationId && e.Status == EscalationState.Open)
            .ExecuteUpdateAsync(set => set.SetProperty(e => e.DraftReply, draft), cancellationToken);

    public async Task<(List<EscalationStaffRow> Items, int Total)> ListEscalationsAsync(
        PageRequest page, EscalationState? status, CancellationToken cancellationToken = default)
    {
        var escalations = dbContext.EscalationRequests.AsNoTracking();
        if (status is { } wanted)
            escalations = escalations.Where(e => e.Status == wanted);

        var total = await escalations.CountAsync(cancellationToken);
        // Open ones first (they wait for staff), then the newest; the id breaks ties so paging is stable.
        var items = await StaffRows(escalations.OrderBy(e => e.Status == EscalationState.Open ? 0 : 1)
                .ThenByDescending(e => e.CreatedAt).ThenBy(e => e.Id).Skip(page.Skip).Take(page.PageSize))
            .ToListAsync(cancellationToken);
        return (items, total);
    }

    public Task<EscalationStaffRow?> GetEscalationForStaffAsync(Guid escalationId, CancellationToken cancellationToken = default) =>
        StaffRows(dbContext.EscalationRequests.AsNoTracking().Where(e => e.Id == escalationId)).FirstOrDefaultAsync(cancellationToken);

    private IQueryable<EscalationStaffRow> StaffRows(IQueryable<EscalationRequest> escalations) =>
        from e in escalations
        join member in dbContext.Users on e.RequestedByUserId equals member.Id
        join assignee in dbContext.Users on e.AssignedToUserId equals assignee.Id into assignees
        from assignee in assignees.DefaultIfEmpty()
        select new EscalationStaffRow(
            e.Id, e.Status, e.Reason, e.ConversationId, e.RequestedByUserId,
            member.FirstName, member.LastName, member.Username, member.ProfilePicUrl,
            dbContext.AssistantMessages.Where(m => m.Id == e.QuestionMessageId).Select(m => m.Content).FirstOrDefault(),
            e.CreatedAt, assignee.FirstName, assignee.LastName, assignee.Username, e.AnsweredAt, e.DraftReply);

    public async Task<bool> TryAnswerAsync(
        Guid escalationId, Guid conversationId, Guid staffUserId, AssistantMessage answer, CancellationToken cancellationToken = default)
    {
        var strategy = dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            dbContext.ChangeTracker.Clear();
            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
            // The conditional update is the decision: a parallel answer or close finds the row no longer open.
            var won = await dbContext.EscalationRequests
                .Where(e => e.Id == escalationId && e.Status == EscalationState.Open)
                .ExecuteUpdateAsync(set => set
                    .SetProperty(e => e.Status, EscalationState.Answered)
                    .SetProperty(e => e.AssignedToUserId, staffUserId)
                    .SetProperty(e => e.AnsweredAt, answer.CreatedAt), cancellationToken);
            if (won == 0)
                return false;

            dbContext.AssistantMessages.Add(answer);
            await dbContext.SaveChangesAsync(cancellationToken);
            await dbContext.EscalationRequests.Where(e => e.Id == escalationId)
                .ExecuteUpdateAsync(set => set.SetProperty(e => e.AnswerMessageId, answer.Id), cancellationToken);
            await ReopenConversationAsync(conversationId, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return true;
        });
    }

    public async Task<bool> TryCloseAsync(Guid escalationId, Guid conversationId, Guid staffUserId, CancellationToken cancellationToken = default)
    {
        var strategy = dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
            var won = await dbContext.EscalationRequests
                .Where(e => e.Id == escalationId && e.Status == EscalationState.Open)
                .ExecuteUpdateAsync(set => set
                    .SetProperty(e => e.Status, EscalationState.Closed)
                    .SetProperty(e => e.AssignedToUserId, staffUserId), cancellationToken);
            if (won == 0)
                return false;

            await ReopenConversationAsync(conversationId, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return true;
        });
    }

    /// <summary>After staff dealt with it the member may ask again; a conversation the member closed stays closed.</summary>
    private Task ReopenConversationAsync(Guid conversationId, CancellationToken cancellationToken) =>
        dbContext.AssistantConversations
            .Where(c => c.Id == conversationId && c.Status == AssistantThreadStatus.Escalated)
            .ExecuteUpdateAsync(set => set.SetProperty(c => c.Status, AssistantThreadStatus.Open), cancellationToken);
}
