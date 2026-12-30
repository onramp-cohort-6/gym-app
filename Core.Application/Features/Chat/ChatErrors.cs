using Core.Application.Common;

namespace Core.Application.Features.Chat;

internal static class ChatErrors
{
    public static readonly Error ConversationNotFound = Error.NotFound("Conversation.NotFound", "Conversation not found.");

    public static readonly Error MessageNotFound = Error.NotFound("Message.NotFound", "Message not found.");

    public static readonly Error MessageNotModeratable = Error.Validation(
        "Message.NotModeratable", "Only a General channel message can be hidden here. Direct messages go through report cases.");

    public static readonly Error StoryNotFound = Error.NotFound(
        "Story.NotFound", "That story is gone or is not your partner's.");

    public static readonly Error StoryReplyNotAllowed = Error.Validation(
        "Message.StoryReplyNotAllowed", "A story reply is only possible in a direct chat.");
}
