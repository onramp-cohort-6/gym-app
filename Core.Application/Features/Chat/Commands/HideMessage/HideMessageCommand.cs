using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.Chat.Contracts;

namespace Core.Application.Features.Chat.Commands.HideMessage;

/// <summary>Staff hide a General channel message (<c>POST /moderation/messages/{id}/hide</c>): "removed by staff".</summary>
[RequiresFeature(FeatureRegistry.Keys.GymChat)]
public sealed record HideMessageCommand(Guid MessageId, string Reason) : ICommand<MessageModerationResultDto>;
