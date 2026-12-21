using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Chat.Contracts;

/// <summary>
/// One conversation, Direct or the gym's General channel. <see cref="Name"/> is set for General;
/// <see cref="Partner"/> and <see cref="PartnerLastReadAt"/> (for seen ticks) only for Direct.
/// </summary>
public sealed record ConversationDto(
    Guid Id, ConversationType Type, string? Name, MemberRef? Partner, bool IsReadOnly, bool IsMuted, DateTimeOffset? PartnerLastReadAt);

/// <summary>The story a direct message replies to; IsExpired once the story is older than 24 hours.</summary>
public sealed record ReplyToStoryDto(Guid StoryId, string? ThumbnailUrl, bool IsExpired);

/// <summary>
/// One message. Body is empty when Deleted (by the sender) or Hidden (by staff). SenderName and SenderAvatarUrl
/// are there because General has many senders.
/// </summary>
public sealed record ChatMessageDto(
    Guid Id,
    Guid SenderUserId,
    string SenderName,
    string? SenderAvatarUrl,
    string Body,
    MessageStatus Status,
    DateTimeOffset SentAt,
    ReplyToStoryDto? ReplyToStory);

/// <summary>Body of <c>POST /conversations/{id}/messages</c>: up to 2000 characters; a story reply is for partners only.</summary>
public sealed record SendMessageRequest(string Body, Guid? ReplyToStoryId);

/// <summary>When the caller last read the conversation.</summary>
public sealed record ReadReceiptDto(DateTimeOffset LastReadAt);
