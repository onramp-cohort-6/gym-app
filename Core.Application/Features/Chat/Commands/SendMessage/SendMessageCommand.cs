using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.Chat.Contracts;

namespace Core.Application.Features.Chat.Commands.SendMessage;

/// <summary>Send a message to a conversation (<c>POST /conversations/{id}/messages</c>).</summary>
[RequiresFeature(FeatureRegistry.Keys.GymChat)]
public sealed record SendMessageCommand(Guid ConversationId, SendMessageRequest Message) : ICommand<ChatMessageDto>;
