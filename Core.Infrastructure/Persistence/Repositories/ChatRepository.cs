using Microsoft.EntityFrameworkCore;
using Npgsql;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Chat;
using Core.Domain.Media;
using Core.Domain.Social;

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
            ConversationId = conversationId,
            UserId = userId,
            WorkspaceId = workspaceId,
            JoinedAt = joinedAt,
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

    public Task<Message?> GetMessageByIdAsync(Guid messageId, CancellationToken cancellationToken = default)
        => dbContext.Messages.FirstOrDefaultAsync(m => m.Id == messageId, cancellationToken);

    // One UPDATE each, so a restore and a sender delete landing together cannot overwrite each other from an earlier read:
    // PostgreSQL applies the second one to the row the first one left.
    public async Task<MessageStatus?> DeleteBySenderAsync(Guid messageId, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        var changed = await dbContext.Messages
            .Where(m => m.Id == messageId && m.DeletedAt == null && m.Status != MessageStatus.Deleted)
            .ExecuteUpdateAsync(u => u
                .SetProperty(m => m.DeletedAt, now)
                .SetProperty(m => m.Status, m => m.Status == MessageStatus.Hidden ? MessageStatus.Hidden : MessageStatus.Deleted),
                cancellationToken);
        return changed == 0 ? null : await StatusAsync(messageId, cancellationToken);
    }

    public async Task<MessageStatus?> RestoreHiddenAsync(Guid messageId, CancellationToken cancellationToken = default)
    {
        var changed = await dbContext.Messages
            .Where(m => m.Id == messageId && m.Status == MessageStatus.Hidden)
            .ExecuteUpdateAsync(u => u
                .SetProperty(m => m.Status, m => m.DeletedAt == null ? MessageStatus.Sent : MessageStatus.Deleted),
                cancellationToken);
        return changed == 0 ? null : await StatusAsync(messageId, cancellationToken);
    }

    private Task<MessageStatus> StatusAsync(Guid messageId, CancellationToken cancellationToken)
        => dbContext.Messages.AsNoTracking().Where(m => m.Id == messageId).Select(m => m.Status).SingleAsync(cancellationToken);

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
               Unread = NotHidden(dbContext.Messages)
                   .Where(m => m.ConversationId == c.Id && m.Status == MessageStatus.Sent && m.SenderUserId != userId
                               && m.SentAt > activeSince && (p.LastReadAt == null || m.SentAt > p.LastReadAt))
                   .Take(UnreadCap).Count(),
               LastActivityAt = NotHidden(dbContext.Messages)
                   .Where(m => m.ConversationId == c.Id)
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
                MessageId = NotHidden(dbContext.Messages)
                    .Where(x => x.ConversationId == c.Id)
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
                    m.Status == MessageStatus.Sent ? m.Body : "", m.Status, m.SentAt, m.ReplyToStoryId),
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
                            join m in NotHidden(dbContext.Messages.AsNoTracking()) on p.ConversationId equals m.ConversationId
                            where m.Status == MessageStatus.Sent && m.SenderUserId != userId
                                  && m.SentAt > activeSince && (p.LastReadAt == null || m.SentAt > p.LastReadAt)
                            select m.Id)
            .Take(UnreadCap + 1).CountAsync(cancellationToken);
        return Math.Min(unread, UnreadCap);
    }

    public Task<List<Guid>> GetParticipantIdsAsync(Guid conversationId, CancellationToken cancellationToken = default)
        => dbContext.ConversationParticipants.AsNoTracking()
            .Where(p => p.ConversationId == conversationId).Select(p => p.UserId).ToListAsync(cancellationToken);

    public async Task<ChatPartnerDetail?> GetPartnerDetailAsync(Guid conversationId, Guid userId, CancellationToken cancellationToken = default)
        => (await dbContext.ConversationParticipants.AsNoTracking()
            .Where(p => p.ConversationId == conversationId && p.UserId != userId)
            .Join(dbContext.Users, p => p.UserId, u => u.Id, (p, u) => new ChatPartnerDetail(
                new ChatPartnerRow(p.ConversationId, u.Id, u.FirstName, u.LastName, u.Username, u.ProfilePicUrl), p.LastReadAt))
            .Take(1).ToListAsync(cancellationToken)).FirstOrDefault();

    public Task<List<StoryReplyRow>> GetStoriesAsync(IReadOnlyCollection<Guid> storyIds, CancellationToken cancellationToken = default)
        => (from p in dbContext.Posts.AsNoTracking()
            where storyIds.Contains(p.Id) && p.Type == PostType.Story
            join a in dbContext.MediaAssets.AsNoTracking() on p.MediaAssetId equals (Guid?)a.Id into media
            from a in media.DefaultIfEmpty()
            // Same rule as the feed: a story its author posted during a stay they left with the content hidden is not live (Hidden).
            let hiddenByLeave = dbContext.WorkspaceMemberships.Any(w =>
                w.UserId == p.AuthorUserId && w.WorkspaceId == p.WorkspaceId && w.ContentHiddenAt != null
                && p.CreatedAt >= w.JoinedAt && p.CreatedAt <= (w.LeftAt ?? w.ContentHiddenAt))
            select new StoryReplyRow(p.Id, p.AuthorUserId, hiddenByLeave ? PostStatus.Hidden : p.Status, p.ExpiresAt, a.ObjectKey, a.ThumbnailKey, (MediaKind?)a.Kind))
            .ToListAsync(cancellationToken);

    public void AddMessage(Message message) => dbContext.Messages.Add(message);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => dbContext.SaveChangesAsync(cancellationToken);

    /// <summary>The conversation's messages without those of a member whose content the gym hides.</summary>
    private IQueryable<Message> VisibleMessages(Guid conversationId)
        => NotHidden(dbContext.Messages.AsNoTracking()).Where(m => m.ConversationId == conversationId);

    /// <summary>
    /// The one rule for "this message is hidden": its sender left a stay of this gym with the content hidden, and the message was
    /// sent during that stay (from the stay's <c>JoinedAt</c>, which is set when the row is made and never moved at approval, and a
    /// member cannot send while pending; up to the leave, or to the hide time while the row is still active). Each stay is judged by
    /// its own row, so keeping the first stay and hiding the second leaves the first one visible.
    /// </summary>
    private IQueryable<Message> NotHidden(IQueryable<Message> messages)
        => messages.Where(m => !dbContext.WorkspaceMemberships.Any(w =>
            w.UserId == m.SenderUserId && w.WorkspaceId == m.WorkspaceId && w.ContentHiddenAt != null
            && m.SentAt >= w.JoinedAt && m.SentAt <= (w.LeftAt ?? w.ContentHiddenAt)));

    /// <summary>The text is selected only for a Sent message: a deleted or hidden body never leaves the database.</summary>
    private IQueryable<ChatMessageRow> Project(IQueryable<Message> messages)
        => messages.Join(dbContext.Users, m => m.SenderUserId, u => u.Id, (m, u) => new ChatMessageRow(
            m.Id, m.SenderUserId, u.FirstName, u.LastName, u.Username, u.ProfilePicUrl,
            m.Status == MessageStatus.Sent ? m.Body : "", m.Status, m.SentAt, m.ReplyToStoryId));
}
