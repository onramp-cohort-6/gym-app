using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;

namespace Core.Application.Features.Chat.Commands.SetConversationMute;

/// <summary>Mute (<c>PUT</c>) or unmute (<c>DELETE</c>) a conversation for me; idempotent. Muting does not stop the live events: the app decides what to show.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymChat)]
public sealed record SetConversationMuteCommand(Guid ConversationId, bool Muted) : ICommand;
