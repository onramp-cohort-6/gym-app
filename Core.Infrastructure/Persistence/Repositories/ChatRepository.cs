using Microsoft.EntityFrameworkCore;
using Npgsql;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Chat;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class ChatRepository(CoreDbContext dbContext) : IChatRepository
{
    public Task<Conversation?> GetConversationAsync(Guid conversationId, CancellationToken cancellationToken = default)
        => dbContext.Conversations.AsNoTracking().FirstOrDefaultAsync(c => c.Id == conversationId, cancellationToken);

    public async Task<Conversation> GetOrCreateGeneralAsync(Guid workspaceId, CancellationToken cancellationToken = default)
    {
        var existing = await FindGeneralAsync(workspaceId, cancellationToken);
        if (existing is not null)
            return existing;

        var conversation = new Conversation
        {
            Id = Guid.NewGuid(),
            WorkspaceId = workspaceId,
            Type = ConversationType.GymChannel,
            Name = "General",
            Status = ConversationStatus.Open,
        };
        dbContext.Conversations.Add(conversation);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return conversation;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Another request created the channel between the read and the insert: read theirs.
            dbContext.Entry(conversation).State = EntityState.Detached;
            return (await FindGeneralAsync(workspaceId, cancellationToken))!;
        }
    }

    private Task<Conversation?> FindGeneralAsync(Guid workspaceId, CancellationToken cancellationToken)
        => dbContext.Conversations.AsNoTracking()
            .FirstOrDefaultAsync(c => c.WorkspaceId == workspaceId && c.Type == ConversationType.GymChannel, cancellationToken);

    public async Task<ConversationParticipant> GetOrCreateParticipantAsync(
        Guid conversationId, Guid workspaceId, Guid userId, DateTimeOffset joinedAt, CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.ConversationParticipants
            .FirstOrDefaultAsync(p => p.ConversationId == conversationId && p.UserId == userId, cancellationToken);
        if (existing is not null)
            return existing;

        var participant = new ConversationParticipant
        {
            ConversationId = conversationId, UserId = userId, WorkspaceId = workspaceId, JoinedAt = joinedAt,
        };
        dbContext.ConversationParticipants.Add(participant);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return participant;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            dbContext.Entry(participant).State = EntityState.Detached;
            return await dbContext.ConversationParticipants
                .FirstAsync(p => p.ConversationId == conversationId && p.UserId == userId, cancellationToken);
        }
    }

    public Task<ConversationParticipant?> GetParticipantAsync(Guid conversationId, Guid userId, CancellationToken cancellationToken = default)
        => dbContext.ConversationParticipants.AsNoTracking()
            .FirstOrDefaultAsync(p => p.ConversationId == conversationId && p.UserId == userId, cancellationToken);

    public Task<List<ChatMessageRow>> ListMessagesAsync(
        Guid conversationId, (DateTimeOffset SentAt, Guid Id)? before, int take, CancellationToken cancellationToken = default)
    {
        var query = VisibleMessages(conversationId);
        if (before is { } b)
            query = query.Where(m => m.SentAt < b.SentAt || (m.SentAt == b.SentAt && m.Id.CompareTo(b.Id) < 0));

        return Project(query.OrderByDescending(m => m.SentAt).ThenByDescending(m => m.Id).Take(take)).ToListAsync(cancellationToken);
    }

    public Task<ChatMessageRow?> GetMessageRowAsync(Guid conversationId, Guid messageId, CancellationToken cancellationToken = default)
        => Project(VisibleMessages(conversationId).Where(m => m.Id == messageId)).FirstOrDefaultAsync(cancellationToken);

    public Task<Message?> GetMessageAsync(Guid conversationId, Guid messageId, CancellationToken cancellationToken = default)
        => dbContext.Messages.FirstOrDefaultAsync(m => m.ConversationId == conversationId && m.Id == messageId, cancellationToken);

    public void AddMessage(Message message) => dbContext.Messages.Add(message);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => dbContext.SaveChangesAsync(cancellationToken);

    /// <summary>The conversation's messages without those of a member whose content the gym hides.</summary>
    private IQueryable<Message> VisibleMessages(Guid conversationId)
        => dbContext.Messages.AsNoTracking()
            .Where(m => m.ConversationId == conversationId)
            .Where(m => !dbContext.WorkspaceMemberships.Any(w =>
                w.UserId == m.SenderUserId && w.WorkspaceId == m.WorkspaceId && w.ContentHiddenAt != null));

    /// <summary>The text is selected only for a Sent message: a deleted or hidden body never leaves the database.</summary>
    private IQueryable<ChatMessageRow> Project(IQueryable<Message> messages)
        => messages.Join(dbContext.Users, m => m.SenderUserId, u => u.Id, (m, u) => new ChatMessageRow(
            m.Id, m.SenderUserId, u.FirstName, u.LastName, u.Username, u.ProfilePicUrl,
            m.Status == MessageStatus.Sent ? m.Body : "", m.Status, m.SentAt));
}
