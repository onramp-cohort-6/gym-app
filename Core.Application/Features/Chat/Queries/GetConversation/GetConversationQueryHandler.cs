using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Chat.Contracts;

namespace Core.Application.Features.Chat.Queries.GetConversation;

public sealed class GetConversationQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IChatRepository chatRepository) : IRequestHandler<GetConversationQuery, Result<ConversationDto>>
{
    public async Task<Result<ConversationDto>> Handle(GetConversationQuery request, CancellationToken cancellationToken)
    {
        var scope = await ChatAccess.ResolveAsync(callerContextService, membershipRepository, chatRepository, request.Id, cancellationToken);
        if (!scope.IsSuccess)
            return Result<ConversationDto>.Failure(scope.Error);

        var (membership, conversation) = (scope.Value!.Membership, scope.Value.Conversation);
        var participant = await chatRepository.GetParticipantAsync(request.Id, membership.UserId, cancellationToken);
        var isMuted = participant?.IsMuted ?? false;
        if (conversation.Type == Domain.Chat.ConversationType.GymChannel)
            return Result<ConversationDto>.Success(ChatMapping.ToGeneralDto(conversation, isMuted));

        var partner = await chatRepository.GetPartnerDetailAsync(conversation.Id, membership.UserId, cancellationToken);
        return Result<ConversationDto>.Success(ChatMapping.ToDirectDto(conversation, partner, isMuted));
    }
}
