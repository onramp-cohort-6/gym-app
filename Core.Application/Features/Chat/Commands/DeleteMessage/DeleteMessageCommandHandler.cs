using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Chat;

namespace Core.Application.Features.Chat.Commands.DeleteMessage;

/// <summary>
/// The row stays with its text (the data model blanks the body 30 days later through a job, #246) but every read path
/// returns an empty body for a Deleted message, so the text is never served again.
/// </summary>
public sealed class DeleteMessageCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IChatRepository chatRepository) : IRequestHandler<DeleteMessageCommand, Result>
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

        // Deleting twice is fine; a message staff hid stays hidden.
        if (message.Status != MessageStatus.Sent)
            return Result.Success();

        message.Status = MessageStatus.Deleted;
        message.DeletedAt = DateTimeOffset.UtcNow;
        await chatRepository.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
