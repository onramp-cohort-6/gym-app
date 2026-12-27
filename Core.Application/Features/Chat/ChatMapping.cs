using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Chat.Contracts;
using Core.Domain.Chat;
using Core.Domain.Identity;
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

    public static string DisplayName(ChatMessageRow r)
    {
        var name = $"{r.FirstName} {r.LastName}".Trim();
        return name.Length > 0 ? name : r.Username ?? string.Empty;
    }

    public static ChatMessageDto ToDto(ChatMessageRow r) => new(
        r.Id, r.SenderUserId, DisplayName(r), r.AvatarUrl,
        r.Status == MessageStatus.Sent ? r.Body : string.Empty,
        ToContract(r.Status), r.SentAt, null);

    public static ConversationDto ToGeneralDto(Conversation conversation, bool isMuted) => new(
        conversation.Id, Contract.ConversationType.General, conversation.Name ?? "General", null,
        conversation.Status == ConversationStatus.ReadOnly, isMuted, null);

    /// <summary>The day the person became an active member: the approval date when there is one, else the day they joined.</summary>
    public static DateTimeOffset ActiveSince(WorkspaceMembership membership) => membership.ApprovedAt ?? membership.JoinedAt;

    public const int PreviewLength = 80;

    public static ConversationListItemDto ToListItem(ChatListRow row, ChatMessageRow? last, ChatPartnerRow? partner)
    {
        var isGeneral = row.Type == ConversationType.GymChannel;
        var lastDto = last is null
            ? null
            : new LastMessageDto(DisplayName(last), Preview(last), last.SentAt, ToContract(last.Status));
        var partnerRef = isGeneral || partner is null
            ? null
            : new Gyms.Contracts.MemberRef(partner.UserId, PartnerName(partner), partner.AvatarUrl);
        return new ConversationListItemDto(
            row.Id,
            isGeneral ? Contract.ConversationType.General : Contract.ConversationType.Direct,
            isGeneral ? row.Name ?? "General" : null,
            partnerRef, lastDto, row.Unread, row.IsMuted, row.Status == ConversationStatus.ReadOnly, row.LastActivityAt);
    }

    /// <summary>The first 80 characters of a Sent message; a deleted or hidden one has no text to show.</summary>
    private static string Preview(ChatMessageRow row)
        => row.Status != MessageStatus.Sent ? string.Empty : row.Body.Length <= PreviewLength ? row.Body : row.Body[..PreviewLength];

    private static string PartnerName(ChatPartnerRow p)
    {
        var name = $"{p.FirstName} {p.LastName}".Trim();
        return name.Length > 0 ? name : p.Username ?? string.Empty;
    }
}
