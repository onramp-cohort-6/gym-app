using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Chat.Contracts;
using Core.Domain.Chat;

namespace Core.Application.Features.Chat.Commands.HideMessage;

/// <summary>
/// Hides a General channel message. A message the sender already deleted stays Deleted (restoring must never bring back
/// text the sender removed), and the answer carries the real status. The reason goes to the activity log, not a column.
/// </summary>
public sealed class HideMessageCommandHandler(
    ICallerContextService callerContextService,
    IChatRepository chatRepository,
    IActivityLogService activityLogService,
    IChatEventPublisher eventPublisher) : IRequestHandler<HideMessageCommand, Result<MessageModerationResultDto>>
{
    public async Task<Result<MessageModerationResultDto>> Handle(HideMessageCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<MessageModerationResultDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var found = await ModerationLookup.FindAsync(chatRepository, request.MessageId, cancellationToken);
        if (!found.IsSuccess)
            return Result<MessageModerationResultDto>.Failure(found.Error);
        var message = found.Value!;

        // Hiding twice is fine; a deleted message stays deleted.
        if (message.Status == MessageStatus.Sent)
        {
            message.Status = MessageStatus.Hidden;
            await chatRepository.SaveChangesAsync(cancellationToken);

            await activityLogService.LogAsync(
                userId: caller.UserId, workspaceId: message.WorkspaceId, entityType: "Message", entityId: message.Id,
                action: "Hidden", metadata: ModerationLookup.Metadata(message, request.Reason.Trim()), cancellationToken: cancellationToken);
            await eventPublisher.MessageDeletedAsync(message.WorkspaceId, message.ConversationId, message.Id, MessageStatus.Hidden, cancellationToken: cancellationToken);
        }

        return Result<MessageModerationResultDto>.Success(new MessageModerationResultDto(message.Id, ChatMapping.ToContract(message.Status)));
    }
}
