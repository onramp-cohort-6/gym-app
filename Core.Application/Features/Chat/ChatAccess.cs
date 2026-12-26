using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Gyms.MyProfile;
using Core.Domain.Chat;
using Core.Domain.Identity;

namespace Core.Application.Features.Chat;

/// <summary>The caller's membership and the conversation they asked for.</summary>
internal sealed record ChatScope(WorkspaceMembership Membership, Conversation Conversation);

/// <summary>
/// Who may use a conversation: an ACTIVE member of the session gym (the caller context already refuses a Pending, Left,
/// Rejected or removed member with 401). A Personal workspace, an API key and a support session are not members.
/// Only the General channel is served; a direct chat answers 404 until direct chats exist.
/// </summary>
internal static class ChatAccess
{
    public static async Task<Result<ChatScope>> ResolveAsync(
        ICallerContextService callerContextService,
        IWorkspaceMembershipRepository membershipRepository,
        IChatRepository chatRepository,
        Guid conversationId,
        CancellationToken cancellationToken)
    {
        var membership = await MyGymMembership.GetAsync(callerContextService, membershipRepository, cancellationToken);
        if (!membership.IsSuccess)
            return Result<ChatScope>.Failure(membership.Error);

        var conversation = await chatRepository.GetConversationAsync(conversationId, cancellationToken);
        if (conversation is null || conversation.Type != ConversationType.GymChannel)
            return Result<ChatScope>.Failure(ChatErrors.ConversationNotFound);

        return Result<ChatScope>.Success(new ChatScope(membership.Value!, conversation));
    }
}
