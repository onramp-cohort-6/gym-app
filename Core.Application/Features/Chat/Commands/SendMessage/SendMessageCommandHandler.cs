using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Chat.Contracts;
using Core.Domain.Chat;

namespace Core.Application.Features.Chat.Commands.SendMessage;

public sealed class SendMessageCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IChatRepository chatRepository) : IRequestHandler<SendMessageCommand, Result<ChatMessageDto>>
{
    public async Task<Result<ChatMessageDto>> Handle(SendMessageCommand request, CancellationToken cancellationToken)
    {
        var scope = await ChatAccess.ResolveAsync(callerContextService, membershipRepository, chatRepository, request.ConversationId, cancellationToken);
        if (!scope.IsSuccess)
            return Result<ChatMessageDto>.Failure(scope.Error);
        var (membership, conversation) = (scope.Value!.Membership, scope.Value.Conversation);

        // A story reply belongs to partners; the General channel has no stories to reply to.
        if (request.Message.ReplyToStoryId is not null)
            return Result<ChatMessageDto>.Failure(ChatErrors.StoryReplyNotAllowed);

        if (conversation.Status == ConversationStatus.ReadOnly)
            return Result<ChatMessageDto>.Failure(Error.Conflict("Conversation.ReadOnly", "This conversation is read only."));

        // The sender is a participant from their first message (the read and mute state hangs on this row).
        await chatRepository.GetOrCreateParticipantAsync(
            conversation.Id, conversation.WorkspaceId, membership.UserId, membership.JoinedAt, cancellationToken);

        var message = new Message
        {
            Id = Guid.NewGuid(),
            WorkspaceId = conversation.WorkspaceId,
            ConversationId = conversation.Id,
            SenderUserId = membership.UserId,
            Body = request.Message.Body.Trim(),
            Status = MessageStatus.Sent,
            SentAt = DateTimeOffset.UtcNow,
        };
        chatRepository.AddMessage(message);
        await chatRepository.SaveChangesAsync(cancellationToken);

        var row = await chatRepository.GetMessageRowAsync(conversation.Id, message.Id, cancellationToken);
        return Result<ChatMessageDto>.Success(ChatMapping.ToDto(row!));
    }
}
