using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Chat.Commands.SetConversationMute;

public sealed class SetConversationMuteCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IChatRepository chatRepository) : IRequestHandler<SetConversationMuteCommand, Result>
{
    public async Task<Result> Handle(SetConversationMuteCommand request, CancellationToken cancellationToken)
    {
        var scope = await ChatAccess.ResolveAsync(callerContextService, membershipRepository, chatRepository, request.ConversationId, cancellationToken);
        if (!scope.IsSuccess)
            return Result.Failure(scope.Error);
        var (membership, conversation) = (scope.Value!.Membership, scope.Value.Conversation);

        var participant = await chatRepository.GetOrCreateParticipantAsync(
            conversation.Id, conversation.WorkspaceId, membership.UserId, membership.JoinedAt, cancellationToken);

        if (participant.IsMuted != request.Muted)
        {
            participant.IsMuted = request.Muted;
            await chatRepository.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }
}
