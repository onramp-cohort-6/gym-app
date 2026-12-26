using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.Chat.Contracts;

namespace Core.Application.Features.Chat.Queries.GetUnreadCount;

/// <summary>Unread messages over my conversations for the tab badge (<c>GET /conversations/unread-count</c>), at most 99.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymChat)]
public sealed record GetUnreadCountQuery : IQuery<UnreadCountDto>;
