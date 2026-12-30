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
    IChatRepository chatRepository,
    IMediaStorage mediaStorage,
    IChatEventPublisher eventPublisher) : IRequestHandler<SendMessageCommand, Result<ChatMessageDto>>
{
    public async Task<Result<ChatMessageDto>> Handle(SendMessageCommand request, CancellationToken cancellationToken)
    {
        var scope = await ChatAccess.ResolveAsync(callerContextService, membershipRepository, chatRepository, request.ConversationId, cancellationToken);
        if (!scope.IsSuccess)
            return Result<ChatMessageDto>.Failure(scope.Error);
        var (membership, conversation) = (scope.Value!.Membership, scope.Value.Conversation);

        if (request.Message.ReplyToStoryId is not null && conversation.Type != ConversationType.Direct)
            return Result<ChatMessageDto>.Failure(ChatErrors.StoryReplyNotAllowed);

        if (conversation.Status == ConversationStatus.ReadOnly)
            return Result<ChatMessageDto>.Failure(Error.Conflict("Conversation.ReadOnly", "This conversation is read only."));

        // A story reply is for partners: the story must be a live one of the person on the other side of this chat.
        if (request.Message.ReplyToStoryId is { } storyId)
        {
            var partner = await chatRepository.GetPartnerDetailAsync(conversation.Id, membership.UserId, cancellationToken);
            var story = (await chatRepository.GetStoriesAsync([storyId], cancellationToken)).FirstOrDefault();
            if (story is null || partner is null || story.AuthorUserId != partner.Partner.UserId || !ChatMapping.IsLive(story, DateTimeOffset.UtcNow))
                return Result<ChatMessageDto>.Failure(ChatErrors.StoryNotFound);
        }

        await chatRepository.GetOrCreateParticipantAsync(
            conversation.Id, conversation.WorkspaceId, membership.UserId, membership.JoinedAt, cancellationToken);

        var message = new Message
        {
            Id = Guid.NewGuid(),
            WorkspaceId = conversation.WorkspaceId,
            ConversationId = conversation.Id,
            SenderUserId = membership.UserId,
            Body = request.Message.Body.Trim(),
            ReplyToStoryId = request.Message.ReplyToStoryId,
            Status = MessageStatus.Sent,
            SentAt = DateTimeOffset.UtcNow,
        };
        chatRepository.AddMessage(message);
        await chatRepository.SaveChangesAsync(cancellationToken);

        var audience = await ChatAccess.AudienceAsync(chatRepository, conversation, cancellationToken);
        await eventPublisher.MessageCreatedAsync(conversation.WorkspaceId, conversation.Id, message.Id, message.SenderUserId, audience, cancellationToken);

        var row = await chatRepository.GetMessageRowAsync(conversation.Id, message.Id, cancellationToken);
        var stories = await ChatMapping.LoadStoriesAsync(chatRepository, mediaStorage, [row!], cancellationToken);
        return Result<ChatMessageDto>.Success(ChatMapping.ToDto(row!, stories));
    }
}
