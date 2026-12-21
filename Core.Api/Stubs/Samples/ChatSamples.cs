using Core.Application.Features.Chat.Contracts;
using Core.Application.Features.Gyms.Contracts;
using static Core.Api.Stubs.Samples.GymSamples;

namespace Core.Api.Stubs.Samples;

/// <summary>
/// M8 sample data for the chats list, seen by Layla. Conversation ids are <c>6a1d0008-0001-…</c> and message ids
/// <c>6a1d0008-0002-…</c>; Layla's direct-chat stubs (P.6L) copy them so both PRs show the same conversations.
/// </summary>
public static class ChatSamples
{
    public static readonly Guid GeneralId = Guid.Parse("6a1d0008-0001-4000-8000-000000000001");

    /// <summary>Rami's General channel message that the report sample is about.</summary>
    public static readonly Guid ReportedGeneralMessageId = Guid.Parse("6a1d0008-0002-4000-8000-000000000007");

    /// <summary>Karim's direct message that the second report sample is about.</summary>
    public static readonly Guid ReportedDirectMessageId = Guid.Parse("6a1d0008-0002-4000-8000-000000000012");

    private static ConversationListItemDto Direct(int n, SampleMember partner, SampleMember sender, string preview, int minutesAgo, int unread,
        bool muted = false, bool readOnly = false) =>
        new(Guid.Parse($"6a1d0008-0001-4000-8000-{n:D12}"), ConversationType.Direct, null, partner.Ref,
            new LastMessageDto(sender.DisplayName, preview, Now.AddMinutes(-minutesAgo), MessageStatus.Sent), unread, muted, readOnly,
            Now.AddMinutes(-minutesAgo));

    public static readonly IReadOnlyList<ConversationListItemDto> Conversations =
    [
        new(GeneralId, ConversationType.General, GymName, null,
            new LastMessageDto(Maya.DisplayName, "Holiday hours are pinned: we close at 14:00 on the 25th.", Now.AddMinutes(-12), MessageStatus.Sent),
            4, false, false, Now.AddMinutes(-12)),
        Direct(2, Omar, Omar, "Leg day tomorrow at 7?", 40, 1),
        Direct(3, Sara, Layla, "Thanks for the stretching tips!", 60 * 26, 0, muted: true),
        Direct(4, Karim, Karim, "Message deleted", 60 * 24 * 9, 0, readOnly: true) with
        {
            LastMessage = new LastMessageDto(Karim.DisplayName, "", Now.AddDays(-9), MessageStatus.Deleted),
        },
    ];

    public static int UnreadTotal => Conversations.Sum(c => c.UnreadCount);
}
