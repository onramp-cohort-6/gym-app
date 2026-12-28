using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.Chat.Contracts;

namespace Core.Application.Features.Chat.Commands.RestoreMessage;

/// <summary>Staff show a hidden General channel message again (<c>POST /moderation/messages/{id}/restore</c>).</summary>
[RequiresFeature(FeatureRegistry.Keys.GymChat)]
public sealed record RestoreMessageCommand(Guid MessageId) : ICommand<MessageModerationResultDto>;
