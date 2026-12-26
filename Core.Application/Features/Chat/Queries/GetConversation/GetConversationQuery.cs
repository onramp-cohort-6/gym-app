using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.Chat.Contracts;

namespace Core.Application.Features.Chat.Queries.GetConversation;

/// <summary>One conversation of the session gym (<c>GET /conversations/{id}</c>); today only the General channel.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymChat)]
public sealed record GetConversationQuery(Guid Id) : IQuery<ConversationDto>;
