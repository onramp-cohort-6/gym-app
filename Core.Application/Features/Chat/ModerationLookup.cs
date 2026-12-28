using System.Text.Json;
using Core.Application.Common;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Chat;

namespace Core.Application.Features.Chat;

/// <summary>Finds the message staff want to moderate: in the session gym (the tenant filter), and in the General channel.</summary>
internal static class ModerationLookup
{
    public static async Task<Result<Message>> FindAsync(IChatRepository chatRepository, Guid messageId, CancellationToken cancellationToken)
    {
        var message = await chatRepository.GetMessageByIdAsync(messageId, cancellationToken);
        if (message is null)
            return Result<Message>.Failure(ChatErrors.MessageNotFound);

        var conversation = await chatRepository.GetConversationAsync(message.ConversationId, cancellationToken);
        if (conversation is null || conversation.Type != ConversationType.GymChannel)
            return Result<Message>.Failure(ChatErrors.MessageNotModeratable);

        return Result<Message>.Success(message);
    }

    /// <summary>Activity log metadata: ids and the staff reason, never the message text.</summary>
    public static string Metadata(Message message, string? reason) =>
        JsonSerializer.Serialize(new { conversationId = message.ConversationId, reason });
}
