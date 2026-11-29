using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Platform.Commands.SetAssistantGrants;

/// <summary>Replaces the whole set of (organisation, role) pairs a support user may enter. Platform admin only.</summary>
public sealed record SetAssistantGrantsCommand(Guid UserId, IReadOnlyList<AssistantGrantInput> Grants) : ICommand;

public sealed record AssistantGrantInput(Guid WorkspaceId, Guid RoleId);
