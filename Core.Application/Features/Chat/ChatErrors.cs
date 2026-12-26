using Core.Application.Common;

namespace Core.Application.Features.Chat;

internal static class ChatErrors
{
    public static readonly Error ConversationNotFound = Error.NotFound("Conversation.NotFound", "Conversation not found.");

    public static readonly Error MessageNotFound = Error.NotFound("Message.NotFound", "Message not found.");

    public static readonly Error StoryReplyNotAllowed = Error.Validation(
        "Message.StoryReplyNotAllowed", "A story reply is only possible in a direct chat.");
}
