using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Chat.Contracts;

namespace Core.Application.Features.Chat.Commands.MarkConversationRead;

public sealed class MarkConversationReadCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IChatRepository chatRepository,
    IChatEventPublisher eventPublisher) : IRequestHandler<MarkConversationReadCommand, Result<ReadReceiptDto>>
{
    public async Task<Result<ReadReceiptDto>> Handle(MarkConversationReadCommand request, CancellationToken cancellationToken)
    {
        var scope = await ChatAccess.ResolveAsync(callerContextService, membershipRepository, chatRepository, request.ConversationId, cancellationToken);
        if (!scope.IsSuccess)
            return Result<ReadReceiptDto>.Failure(scope.Error);
        var (membership, conversation) = (scope.Value!.Membership, scope.Value.Conversation);

        var participant = await chatRepository.GetOrCreateParticipantAsync(
            conversation.Id, conversation.WorkspaceId, membership.UserId, membership.JoinedAt, cancellationToken);

        var now = DateTimeOffset.UtcNow;
        participant.LastReadAt = participant.LastReadAt is { } last && last > now ? last : now;
        await chatRepository.SaveChangesAsync(cancellationToken);

        var audience = await ChatAccess.AudienceAsync(chatRepository, conversation, cancellationToken);
        await eventPublisher.ConversationReadAsync(conversation.WorkspaceId, conversation.Id, membership.UserId, participant.LastReadAt.Value, audience, cancellationToken);
        return Result<ReadReceiptDto>.Success(new ReadReceiptDto(participant.LastReadAt.Value));
    }
}
