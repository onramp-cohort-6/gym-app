using Core.Application.Common;
using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Ai.Contracts;
using Core.Application.Features.Gyms.MyProfile;
using MediatR;

namespace Core.Application.Features.Ai.Assistant;

/// <summary><c>GET /assistant/conversations/{id}</c>: one of my conversations with its escalation, if it has one.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymAiAssistant)]
public sealed record GetAssistantConversationQuery(Guid Id) : IQuery<AssistantConversationDto>;

public sealed class GetAssistantConversationQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IAssistantRepository repository)
    : IRequestHandler<GetAssistantConversationQuery, Result<AssistantConversationDto>>
{
    public async Task<Result<AssistantConversationDto>> Handle(GetAssistantConversationQuery request, CancellationToken cancellationToken)
    {
        var access = await MyGymMembership.GetAsync(callerContextService, membershipRepository, cancellationToken);
        if (!access.IsSuccess)
            return Result<AssistantConversationDto>.Failure(access.Error);

        var conversation = await repository.FindConversationAsync(request.Id, access.Value!.UserId, cancellationToken);
        if (conversation is null)
            return Result<AssistantConversationDto>.Failure(AssistantErrors.ConversationNotFound);

        var escalation = await repository.GetEscalationAsync(conversation.Id, cancellationToken);
        return Result<AssistantConversationDto>.Success(new AssistantConversationDto(
            conversation.Id, conversation.Title, AssistantMapping.ToContract(conversation.Status),
            escalation is null
                ? null
                : new AssistantEscalationSummaryDto(
                    escalation.Id, AssistantMapping.ToContract(escalation.Status), escalation.Question ?? string.Empty,
                    escalation.CreatedAt, escalation.AnsweredAt)));
    }
}
