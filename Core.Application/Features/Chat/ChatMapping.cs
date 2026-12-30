using Core.Application.Common.Interfaces;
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

    public static ChatMessageDto ToDto(ChatMessageRow r, IReadOnlyDictionary<Guid, ReplyToStoryDto>? stories = null) => new(
        r.Id, r.SenderUserId, DisplayName(r), r.AvatarUrl,
        r.Status == MessageStatus.Sent ? r.Body : string.Empty,
        ToContract(r.Status), r.SentAt,
        r.Status == MessageStatus.Sent && r.ReplyToStoryId is { } storyId && stories is not null && stories.TryGetValue(storyId, out var story) ? story : null);

    /// <summary>
    /// The story previews of the messages that reply to one (one statement, and the public URL builder only when there is one). A story
    /// is expired once it is not Published any more or past its expiry; an expired one shows no picture.
    /// </summary>
    public static async Task<IReadOnlyDictionary<Guid, ReplyToStoryDto>> LoadStoriesAsync(
        IChatRepository chatRepository, IMediaStorage mediaStorage, IEnumerable<ChatMessageRow> rows, CancellationToken cancellationToken)
    {
        var ids = rows.Where(r => r.Status == MessageStatus.Sent && r.ReplyToStoryId is not null).Select(r => r.ReplyToStoryId!.Value).Distinct().ToList();
        if (ids.Count == 0)
            return new Dictionary<Guid, ReplyToStoryDto>();

        var stories = await chatRepository.GetStoriesAsync(ids, cancellationToken);
        var publicUrl = await mediaStorage.GetPublicUrlBuilderAsync(cancellationToken);
        var now = DateTimeOffset.UtcNow;
        return stories.ToDictionary(s => s.StoryId, s =>
        {
            var expired = !IsLive(s, now);
            var key = s.Kind == Domain.Media.MediaKind.Video ? s.ThumbnailKey : s.ObjectKey;
            return new ReplyToStoryDto(s.StoryId, expired || key is null ? null : publicUrl?.Invoke(key), expired);
        });
    }

    /// <summary>A story people can still see and reply to.</summary>
    public static bool IsLive(StoryReplyRow story, DateTimeOffset now)
        => story.Status == Domain.Social.PostStatus.Published && (story.ExpiresAt is null || story.ExpiresAt > now);

    public static ConversationDto ToDirectDto(Conversation conversation, ChatPartnerDetail? partner, bool isMuted) => new(
        conversation.Id, Contract.ConversationType.Direct, null,
        partner is null ? null : new Contract.MemberRef(partner.Partner.UserId, PartnerName(partner.Partner), partner.Partner.AvatarUrl),
        conversation.Status == ConversationStatus.ReadOnly, isMuted, partner?.LastReadAt);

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
