using Core.Application.Features.Chat.Contracts;
using Core.Application.Features.Gyms.Contracts;
using static Core.Api.Stubs.Samples.GymSamples;

namespace Core.Api.Stubs.Samples;

/// <summary>
/// M8 conversation samples, seen by Layla. The ids are the same as the chats list stubs (P.6Y): the General channel
/// <c>6a1d0008-0001-…01</c> and the chats with Omar (…02), Sara (…03, muted) and Karim (…04, read-only); messages are
/// <c>6a1d0008-0002-…</c>, with Rami's General message …07 and Karim's direct message …12 the ones in the report samples.
/// The last message of each conversation matches the chats list.
/// </summary>
public static class DirectChatSamples
{
    public static readonly Guid GeneralId = Guid.Parse("6a1d0008-0001-4000-8000-000000000001");
    public static readonly Guid OmarChatId = Guid.Parse("6a1d0008-0001-4000-8000-000000000002");
    public static readonly Guid SaraChatId = Guid.Parse("6a1d0008-0001-4000-8000-000000000003");
    public static readonly Guid KarimChatId = Guid.Parse("6a1d0008-0001-4000-8000-000000000004");

    public static readonly IReadOnlyList<ConversationDto> Conversations =
    [
        new(GeneralId, ConversationType.General, GymName, null, false, false, null),
        new(OmarChatId, ConversationType.Direct, null, Omar.Ref, false, false, Now.AddMinutes(-30)),
        new(SaraChatId, ConversationType.Direct, null, Sara.Ref, false, true, Now.AddHours(-25)),
        new(KarimChatId, ConversationType.Direct, null, Karim.Ref, true, false, Now.AddDays(-9)),
    ];

    public static ConversationDto Conversation(Guid id) => Conversations.FirstOrDefault(c => c.Id == id) ?? Conversations[1] with { Id = id };

    private static ChatMessageDto Msg(int n, SampleMember sender, string body, int minutesAgo, MessageStatus status = MessageStatus.Sent,
        ReplyToStoryDto? story = null) =>
        new(Guid.Parse($"6a1d0008-0002-4000-8000-{n:D12}"), sender.UserId, sender.DisplayName, sender.AvatarUrl,
            status == MessageStatus.Sent ? body : "", status, Now.AddMinutes(-minutesAgo), story);

    /// <summary>Messages per conversation, newest first.</summary>
    private static readonly Dictionary<Guid, IReadOnlyList<ChatMessageDto>> Messages = new()
    {
        [GeneralId] =
        [
            Msg(8, Maya, "Holiday hours are pinned: we close at 14:00 on the 25th.", 12),
            Msg(7, Rami, "Anyone want cheap pre-workout? Message me, no questions asked.", 60 * 5 + 10),
            Msg(6, Karim, "", 60 * 7, MessageStatus.Hidden),
            Msg(5, Hadi, "Spin is full tomorrow, Saturday 07:30 still has 6 spots.", 60 * 9),
            Msg(4, Sara, "Who left a blue water bottle in Studio A?", 60 * 20),
            Msg(3, Nour, "صباح الخير! من يأتي إلى حصة اليوغا اليوم؟", 60 * 26),
            Msg(2, Omar, "", 60 * 30, MessageStatus.Deleted),
            Msg(1, Layla, "Great HIIT class tonight, thanks Hadi!", 60 * 50),
        ],
        [OmarChatId] =
        [
            Msg(11, Omar, "Leg day tomorrow at 7?", 40),
            Msg(10, Layla, "Thanks! Knees felt better with the wider stance.", 60 * 23,
                story: new ReplyToStoryDto(Guid.Parse("6a1d0007-0001-4000-8000-000000000011"),
                    "https://cdn.example.com/media/6a1d0007-0009-4000-8000-000000000011-thumb.webp", true)),
            Msg(9, Omar, "Nice squats this morning!", 60 * 24),
        ],
        [SaraChatId] =
        [
            Msg(15, Layla, "Thanks for the stretching tips!", 60 * 26),
            Msg(14, Sara, "Try the 90/90 stretch after spin, it helps a lot.", 60 * 27),
        ],
        [KarimChatId] =
        [
            Msg(13, Karim, "", 60 * 24 * 9, MessageStatus.Deleted),
            Msg(12, Karim, "Why do you even bother coming, you never finish a set.", 60 * 24 * 10),
        ],
    };

    public static IReadOnlyList<ChatMessageDto> MessagesOf(Guid id) => Messages.TryGetValue(id, out var list) ? list : Messages[OmarChatId];
}
