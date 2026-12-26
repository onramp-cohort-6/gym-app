using Core.Application.Common;

namespace Core.Application.Features.Chat;

internal static class ChatErrors
{
    /// <summary>Unknown, another gym's, or a chat that is not the General channel (direct chats arrive with #196).</summary>
    public static readonly Error ConversationNotFound = Error.NotFound("Conversation.NotFound", "Conversation not found.");

    /// <summary>Unknown, in another conversation, or not written by the caller.</summary>
    public static readonly Error MessageNotFound = Error.NotFound("Message.NotFound", "Message not found.");

    public static readonly Error StoryReplyNotAllowed = Error.Validation(
        "Message.StoryReplyNotAllowed", "A story reply is only possible in a direct chat.");
}
