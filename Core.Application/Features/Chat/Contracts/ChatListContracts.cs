using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Chat.Contracts;

/// <summary>The last message of a conversation, as the chats list shows it.</summary>
public sealed record LastMessageDto(string SenderName, string BodyPreview, DateTimeOffset SentAt, MessageStatus Status);

/// <summary>
/// One row of <c>GET /conversations</c>. <see cref="Name"/> is set for General; <see cref="Partner"/> only for Direct.
/// </summary>
public sealed record ConversationListItemDto(
    Guid Id,
    ConversationType Type,
    string? Name,
    MemberRef? Partner,
    LastMessageDto? LastMessage,
    int UnreadCount,
    bool IsMuted,
    bool IsReadOnly,
    DateTimeOffset LastActivityAt);

/// <summary>Unread messages over every conversation, for the tab badge.</summary>
public sealed record UnreadCountDto(int Total);

/// <summary>Body of <c>POST /moderation/messages/{id}/hide</c>.</summary>
public sealed record HideMessageRequest(string Reason);

/// <summary>A General channel message after staff hid or restored it.</summary>
public sealed record MessageModerationResultDto(Guid Id, MessageStatus Status);
