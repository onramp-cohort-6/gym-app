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
/// Who may use a conversation: an ACTIVE member of a Managed session gym. The General channel is open to all of them; a direct chat
/// only to its two participants. Anyone else, and another gym's id, gets the same 404.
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
        if (conversation is null)
            return Result<ChatScope>.Failure(ChatErrors.ConversationNotFound);

        if (conversation.Type == ConversationType.Direct)
        {
            var mine = await chatRepository.GetParticipantAsync(conversation.Id, membership.Value!.UserId, cancellationToken);
            if (mine is null || mine.LeftAt is not null)
                return Result<ChatScope>.Failure(ChatErrors.ConversationNotFound);
        }

        return Result<ChatScope>.Success(new ChatScope(membership.Value!, conversation));
    }

    /// <summary>
    /// Who a live event of this conversation goes to: both partners of a direct chat, null for General (the gym group). Read after the
    /// save, so a failure here cannot undo the change.
    /// </summary>
    public static async Task<IReadOnlyCollection<Guid>?> AudienceAsync(
        IChatRepository chatRepository, Conversation conversation, CancellationToken cancellationToken)
        => conversation.Type == ConversationType.Direct
            ? await chatRepository.GetParticipantIdsAsync(conversation.Id, cancellationToken)
            : null;
}
