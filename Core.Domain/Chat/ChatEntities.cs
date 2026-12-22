using Core.Domain.Common;

namespace Core.Domain.Chat;

/// <summary>Kind of conversation (ER: <c>Conversations.Type</c>). The API calls the gym channel <c>General</c>.</summary>
public enum ConversationType
{
    /// <summary>Two training partners.</summary>
    Direct = 1,

    /// <summary>The one General channel of a gym; every active member takes part.</summary>
    GymChannel = 2,
}

/// <summary>Whether new messages are allowed (ER: <c>Conversations.Status</c>).</summary>
public enum ConversationStatus
{
    Open = 1,

    /// <summary>The partnership ended: history stays, nobody can send.</summary>
    ReadOnly = 2,
}

/// <summary>State of a message (ER: <c>Messages.Status</c>).</summary>
public enum MessageStatus
{
    Sent = 1,

    /// <summary>Deleted by its sender; shows as deleted.</summary>
    Deleted = 2,

    /// <summary>Hidden by staff after a report.</summary>
    Hidden = 3,
}

/// <summary>A direct chat between two partners or the gym's General channel. Messages stay in PostgreSQL.</summary>
public sealed class Conversation : AuditableEntity, IGymScoped
{
    public const int NameMaxLength = 100;
    public const int DirectKeyMaxLength = 80;

    public Guid WorkspaceId { get; set; }
    public ConversationType Type { get; set; }

    /// <summary>"General" for the gym channel; null for a direct chat.</summary>
    public string? Name { get; set; }

    /// <summary>The two user ids, sorted and joined (<see cref="DirectKeyFor"/>); unique per gym. Null for the gym channel.</summary>
    public string? DirectKey { get; set; }

    public ConversationStatus Status { get; set; } = ConversationStatus.Open;

    /// <summary>Set when the partnership ends and the chat becomes read-only.</summary>
    public DateTimeOffset? ClosedAt { get; set; }

    /// <summary>The same key for (a, b) and (b, a), so one pair of partners has one direct chat per gym.</summary>
    public static string DirectKeyFor(Guid a, Guid b)
        => a.CompareTo(b) <= 0 ? $"{a:N}:{b:N}" : $"{b:N}:{a:N}";
}

/// <summary>One user in one conversation. The key is (ConversationId, UserId).</summary>
public sealed class ConversationParticipant : IGymScoped
{
    public Guid ConversationId { get; set; }
    public Guid UserId { get; set; }

    /// <summary>Same gym as the conversation.</summary>
    public Guid WorkspaceId { get; set; }

    public DateTimeOffset JoinedAt { get; set; }

    /// <summary>Seen ticks: every message sent up to this time is read.</summary>
    public DateTimeOffset? LastReadAt { get; set; }

    public bool IsMuted { get; set; }
    public DateTimeOffset? LeftAt { get; set; }
}

/// <summary>A text message (V1: text only, no editing).</summary>
public sealed class Message : AuditableEntity, IGymScoped
{
    public const int BodyMaxLength = 2000;

    public Guid WorkspaceId { get; set; }
    public Guid ConversationId { get; set; }
    public Guid SenderUserId { get; set; }
    public string Body { get; set; } = null!;

    /// <summary>The story this message replies to (partners only). Plain id for now: <c>Posts</c> is added by Module 7, which adds the foreign key.</summary>
    public Guid? ReplyToStoryId { get; set; }

    public MessageStatus Status { get; set; } = MessageStatus.Sent;
    public DateTimeOffset SentAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
}
