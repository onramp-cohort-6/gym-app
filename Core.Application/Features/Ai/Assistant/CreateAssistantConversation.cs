using Core.Application.Common;
using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Ai.Contracts;
using Core.Application.Features.Gyms.MyProfile;
using Core.Domain.Ai;
using MediatR;

namespace Core.Application.Features.Ai.Assistant;

/// <summary><c>POST /assistant/conversations</c>: an empty conversation of the caller's, titled by its first question.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymAiAssistant)]
public sealed record CreateAssistantConversationCommand : ICommand<AssistantConversationCreatedDto>;

public sealed class CreateAssistantConversationCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository membershipRepository,
    IAssistantRepository repository)
    : IRequestHandler<CreateAssistantConversationCommand, Result<AssistantConversationCreatedDto>>
{
    public async Task<Result<AssistantConversationCreatedDto>> Handle(
        CreateAssistantConversationCommand request, CancellationToken cancellationToken)
    {
        var access = await MyGymMembership.GetAsync(callerContextService, membershipRepository, cancellationToken);
        if (!access.IsSuccess)
            return Result<AssistantConversationCreatedDto>.Failure(access.Error);

        var conversation = new AssistantConversation
        {
            Id = Guid.NewGuid(),
            WorkspaceId = access.Value!.WorkspaceId,
            UserId = access.Value.UserId,
            Title = AssistantAnswering.DefaultTitle,
            Status = AssistantThreadStatus.Open,
        };
        await repository.AddConversationAsync(conversation, cancellationToken);

        return Result<AssistantConversationCreatedDto>.Success(
            new AssistantConversationCreatedDto(conversation.Id, conversation.Title, AssistantConversationStatus.Open));
    }
}
