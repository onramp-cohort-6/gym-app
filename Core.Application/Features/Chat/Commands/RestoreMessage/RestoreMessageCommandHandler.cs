using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Chat.Contracts;
using Core.Domain.Chat;

namespace Core.Application.Features.Chat.Commands.RestoreMessage;

/// <summary>
/// Restores a hidden General channel message. A Sent or Deleted message is left as it is and the real status is returned.
/// A hidden message its sender deleted meanwhile (<c>DeletedAt</c> set) goes back to Deleted, never to Sent: a restore can
/// never bring back text the sender removed.
/// </summary>
public sealed class RestoreMessageCommandHandler(
    ICallerContextService callerContextService,
    IChatRepository chatRepository,
    IActivityLogService activityLogService,
    IChatEventPublisher eventPublisher) : IRequestHandler<RestoreMessageCommand, Result<MessageModerationResultDto>>
{
    public async Task<Result<MessageModerationResultDto>> Handle(RestoreMessageCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<MessageModerationResultDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var found = await ModerationLookup.FindAsync(chatRepository, request.MessageId, cancellationToken);
        if (!found.IsSuccess)
            return Result<MessageModerationResultDto>.Failure(found.Error);
        var message = found.Value!;

        if (message.Status == MessageStatus.Hidden)
        {
            message.Status = message.DeletedAt is null ? MessageStatus.Sent : MessageStatus.Deleted;
            await chatRepository.SaveChangesAsync(cancellationToken);

            await activityLogService.LogAsync(
                userId: caller.UserId, workspaceId: message.WorkspaceId, entityType: "Message", entityId: message.Id,
                action: "Restored", metadata: ModerationLookup.Metadata(message, null), cancellationToken: cancellationToken);
            await eventPublisher.MessageDeletedAsync(message.WorkspaceId, message.ConversationId, message.Id, message.Status, cancellationToken);
        }

        return Result<MessageModerationResultDto>.Success(new MessageModerationResultDto(message.Id, ChatMapping.ToContract(message.Status)));
    }
}
