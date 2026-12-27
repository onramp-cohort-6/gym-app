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

    /// <summary>Unread cap per conversation and for the badge (the app shows 99+).</summary>
    private const int UnreadCap = 99;

    public async Task<ChatListRow?> GetGeneralRowAsync(
        Guid conversationId, Guid userId, DateTimeOffset activeSince, CancellationToken cancellationToken = default)
        => (await ListRows(userId, activeSince).Where(r => r.Id == conversationId).Take(1)
            .Select(ToRow).ToListAsync(cancellationToken)).FirstOrDefault();

    public Task<List<ChatListRow>> ListDirectAsync(
        Guid userId, DateTimeOffset activeSince, (DateTimeOffset At, Guid Id)? before, int take, CancellationToken cancellationToken = default)
    {
        var rows = ListRows(userId, activeSince).Where(r => r.Type == ConversationType.Direct);
        if (before is { } b)
            rows = rows.Where(r => r.LastActivityAt < b.At || (r.LastActivityAt == b.At && r.Id.CompareTo(b.Id) < 0));
        return rows.OrderByDescending(r => r.LastActivityAt).ThenByDescending(r => r.Id).Take(take).Select(ToRow).ToListAsync(cancellationToken);
    }

    private static readonly System.Linq.Expressions.Expression<Func<ListRow, ChatListRow>> ToRow =
        r => new ChatListRow(r.Id, r.Type, r.Name, r.Status, r.IsMuted, r.Unread, r.LastActivityAt);

    /// <summary>A list row before it becomes a <see cref="ChatListRow"/> (an anonymous-style shape EF can filter and order on).</summary>
    private sealed class ListRow
    {
        public Guid Id { get; init; }
        public ConversationType Type { get; init; }
        public string? Name { get; init; }
        public ConversationStatus Status { get; init; }
        public bool IsMuted { get; init; }
        public int Unread { get; init; }
        public DateTimeOffset LastActivityAt { get; init; }
    }

    /// <summary>
    /// My conversations with unread and last activity as sub-selects (one statement). Unread: Sent messages of others, newer than
    /// my last read and than the day I became an active member, without senders whose content the gym hides; at most 99 are counted.
    /// </summary>
    private IQueryable<ListRow> ListRows(Guid userId, DateTimeOffset activeSince)
        => from p in dbContext.ConversationParticipants.AsNoTracking()
           where p.UserId == userId && p.LeftAt == null
           join c in dbContext.Conversations.AsNoTracking() on p.ConversationId equals c.Id
           select new ListRow
           {
               Id = c.Id,
               Type = c.Type,
               Name = c.Name,
               Status = c.Status,
               IsMuted = p.IsMuted,
               Unread = dbContext.Messages
                   .Where(m => m.ConversationId == c.Id && m.Status == MessageStatus.Sent && m.SenderUserId != userId
                               && m.SentAt > activeSince && (p.LastReadAt == null || m.SentAt > p.LastReadAt)
                               && !dbContext.WorkspaceMemberships.Any(w =>
                                   w.UserId == m.SenderUserId && w.WorkspaceId == m.WorkspaceId && w.ContentHiddenAt != null
                                   && m.SentAt <= (w.LeftAt ?? w.ContentHiddenAt)))
                   .Take(UnreadCap).Count(),
               LastActivityAt = dbContext.Messages
                   .Where(m => m.ConversationId == c.Id
                               && !dbContext.WorkspaceMemberships.Any(w =>
                                   w.UserId == m.SenderUserId && w.WorkspaceId == m.WorkspaceId && w.ContentHiddenAt != null
                                   && m.SentAt <= (w.LeftAt ?? w.ContentHiddenAt)))
                   .Max(m => (DateTimeOffset?)m.SentAt) ?? c.CreatedAt,
           };

    public async Task<List<(Guid ConversationId, ChatMessageRow Message)>> GetLastMessagesAsync(
        IReadOnlyCollection<Guid> conversationIds, CancellationToken cancellationToken = default)
    {
        if (conversationIds.Count == 0)
            return [];

        // One top-1 read per conversation, newest visible first: the work follows the number of conversations asked for, never the
        // number of messages in them (index ConversationId, SentAt).
        var newestIds = await dbContext.Conversations.AsNoTracking()
            .Where(c => conversationIds.Contains(c.Id))
            .Select(c => new
            {
                ConversationId = c.Id,
                MessageId = dbContext.Messages
                    .Where(x => x.ConversationId == c.Id
                                && !dbContext.WorkspaceMemberships.Any(w =>
                                    w.UserId == x.SenderUserId && w.WorkspaceId == x.WorkspaceId && w.ContentHiddenAt != null
                                    && x.SentAt <= (w.LeftAt ?? w.ContentHiddenAt)))
                    .OrderByDescending(x => x.SentAt).ThenByDescending(x => x.Id)
                    .Select(x => (Guid?)x.Id).FirstOrDefault(),
            })
            .Where(x => x.MessageId != null)
            .ToListAsync(cancellationToken);
        if (newestIds.Count == 0)
            return [];

        var wanted = newestIds.Select(x => x.MessageId!.Value).ToList();
        var rows = await dbContext.Messages.AsNoTracking()
            .Where(m => wanted.Contains(m.Id))
            .Join(dbContext.Users, m => m.SenderUserId, u => u.Id, (m, u) => new
            {
                m.ConversationId,
                Row = new ChatMessageRow(
                    m.Id, m.SenderUserId, u.FirstName, u.LastName, u.Username, u.ProfilePicUrl,
                    m.Status == MessageStatus.Sent ? m.Body : "", m.Status, m.SentAt),
            })
            .ToListAsync(cancellationToken);
        return [.. rows.Select(r => (r.ConversationId, r.Row))];
    }

    public Task<List<ChatPartnerRow>> GetPartnersAsync(
        Guid userId, IReadOnlyCollection<Guid> conversationIds, CancellationToken cancellationToken = default)
        => dbContext.ConversationParticipants.AsNoTracking()
            .Where(p => conversationIds.Contains(p.ConversationId) && p.UserId != userId)
            .Join(dbContext.Users, p => p.UserId, u => u.Id,
                (p, u) => new ChatPartnerRow(p.ConversationId, u.Id, u.FirstName, u.LastName, u.Username, u.ProfilePicUrl))
            .ToListAsync(cancellationToken);

    public async Task<int> CountUnreadAsync(Guid userId, DateTimeOffset activeSince, CancellationToken cancellationToken = default)
    {
        var unread = await (from p in dbContext.ConversationParticipants.AsNoTracking()
                            where p.UserId == userId && p.LeftAt == null && !p.IsMuted
                            join m in dbContext.Messages.AsNoTracking() on p.ConversationId equals m.ConversationId
                            where m.Status == MessageStatus.Sent && m.SenderUserId != userId
                                  && m.SentAt > activeSince && (p.LastReadAt == null || m.SentAt > p.LastReadAt)
                                  && !dbContext.WorkspaceMemberships.Any(w =>
                                      w.UserId == m.SenderUserId && w.WorkspaceId == m.WorkspaceId && w.ContentHiddenAt != null
                                   && m.SentAt <= (w.LeftAt ?? w.ContentHiddenAt))
                            select m.Id)
            .Take(UnreadCap + 1).CountAsync(cancellationToken);
        return Math.Min(unread, UnreadCap);
    }

    public void AddMessage(Message message) => dbContext.Messages.Add(message);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => dbContext.SaveChangesAsync(cancellationToken);

    /// <summary>The conversation's messages without those of a member whose content the gym hides.</summary>
    private IQueryable<Message> VisibleMessages(Guid conversationId)
        => dbContext.Messages.AsNoTracking()
            .Where(m => m.ConversationId == conversationId)
            .Where(m => !dbContext.WorkspaceMemberships.Any(w =>
                w.UserId == m.SenderUserId && w.WorkspaceId == m.WorkspaceId && w.ContentHiddenAt != null
                                   && m.SentAt <= (w.LeftAt ?? w.ContentHiddenAt)));

    /// <summary>The text is selected only for a Sent message: a deleted or hidden body never leaves the database.</summary>
    private IQueryable<ChatMessageRow> Project(IQueryable<Message> messages)
        => messages.Join(dbContext.Users, m => m.SenderUserId, u => u.Id, (m, u) => new ChatMessageRow(
            m.Id, m.SenderUserId, u.FirstName, u.LastName, u.Username, u.ProfilePicUrl,
            m.Status == MessageStatus.Sent ? m.Body : "", m.Status, m.SentAt));
}
