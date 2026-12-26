using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;

namespace Core.Application.Features.Chat.Commands.DeleteMessage;

/// <summary>Delete my own message (<c>DELETE /conversations/{id}/messages/{messageId}</c>); a soft delete.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymChat)]
public sealed record DeleteMessageCommand(Guid ConversationId, Guid MessageId) : ICommand;
