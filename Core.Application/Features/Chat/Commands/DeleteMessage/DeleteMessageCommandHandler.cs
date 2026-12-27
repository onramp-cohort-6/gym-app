using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Chat;

namespace Core.Application.Features.Chat.Commands.DeleteMessage;

/// <summary>Soft delete: the row keeps its text for the 30-day job (#246) but every read returns an empty body.</summary>
public sealed class DeleteMessageCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IChatRepository chatRepository,
    IChatEventPublisher eventPublisher) : IRequestHandler<DeleteMessageCommand, Result>
{
    public async Task<Result> Handle(DeleteMessageCommand request, CancellationToken cancellationToken)
    {
        var scope = await ChatAccess.ResolveAsync(callerContextService, membershipRepository, chatRepository, request.ConversationId, cancellationToken);
        if (!scope.IsSuccess)
            return Result.Failure(scope.Error);
        var (membership, conversation) = (scope.Value!.Membership, scope.Value.Conversation);

        var message = await chatRepository.GetMessageAsync(conversation.Id, request.MessageId, cancellationToken);
        if (message is null || message.SenderUserId != membership.UserId)
            return Result.Failure(ChatErrors.MessageNotFound);

        // Deleting twice is fine. A message staff hid stays Hidden for everyone, but the sender's delete is still recorded
        // (DeletedAt), so a later restore goes to Deleted and never brings the text back.
        if (message.Status == MessageStatus.Hidden)
        {
            if (message.DeletedAt is null)
            {
                message.DeletedAt = DateTimeOffset.UtcNow;
                await chatRepository.SaveChangesAsync(cancellationToken);
            }
            return Result.Success();
        }
        if (message.Status != MessageStatus.Sent)
            return Result.Success();

        message.Status = MessageStatus.Deleted;
        message.DeletedAt = DateTimeOffset.UtcNow;
        await chatRepository.SaveChangesAsync(cancellationToken);

        await eventPublisher.MessageDeletedAsync(conversation.WorkspaceId, conversation.Id, message.Id, MessageStatus.Deleted, cancellationToken);
        return Result.Success();
    }
}
