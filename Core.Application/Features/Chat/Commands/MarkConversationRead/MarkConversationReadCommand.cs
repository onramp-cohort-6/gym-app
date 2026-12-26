using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.Chat.Contracts;

namespace Core.Application.Features.Chat.Commands.MarkConversationRead;

/// <summary>Mark the conversation read up to now (<c>PUT /conversations/{id}/read</c>).</summary>
[RequiresFeature(FeatureRegistry.Keys.GymChat)]
public sealed record MarkConversationReadCommand(Guid ConversationId) : ICommand<ReadReceiptDto>;
