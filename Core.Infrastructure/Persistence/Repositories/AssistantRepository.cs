using Core.Application.Features.Ai.Assistant;
using Core.Domain.Ai;
using Microsoft.EntityFrameworkCore;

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
}
