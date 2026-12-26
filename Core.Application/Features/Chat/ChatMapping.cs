using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Chat.Contracts;
using Core.Domain.Chat;
using Contract = Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Chat;

internal static class ChatMapping
{
    public static Contract.MessageStatus ToContract(MessageStatus status) => status switch
    {
        MessageStatus.Deleted => Contract.MessageStatus.Deleted,
        MessageStatus.Hidden => Contract.MessageStatus.Hidden,
        _ => Contract.MessageStatus.Sent,
    };

    /// <summary>First and last name, else the username, else empty (the same rule as the member lists).</summary>
    public static string DisplayName(ChatMessageRow r)
    {
        var name = $"{r.FirstName} {r.LastName}".Trim();
        return name.Length > 0 ? name : r.Username ?? string.Empty;
    }

    /// <summary>The body is empty for Deleted and Hidden even if a row carried text (the repository never reads it).</summary>
    public static ChatMessageDto ToDto(ChatMessageRow r) => new(
        r.Id, r.SenderUserId, DisplayName(r), r.AvatarUrl,
        r.Status == MessageStatus.Sent ? r.Body : string.Empty,
        ToContract(r.Status), r.SentAt, null);

    public static ConversationDto ToGeneralDto(Conversation conversation, bool isMuted) => new(
        conversation.Id, Contract.ConversationType.General, conversation.Name ?? "General", null,
        conversation.Status == ConversationStatus.ReadOnly, isMuted, null);
}
