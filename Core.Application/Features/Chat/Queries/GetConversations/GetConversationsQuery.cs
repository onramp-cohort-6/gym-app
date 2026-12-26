using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Paging;
using Core.Application.Features.Chat.Contracts;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Chat.Queries.GetConversations;

/// <summary>My conversations (<c>GET /conversations</c>): General first on the first page, then direct chats by last activity.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymChat)]
public sealed record GetConversationsQuery(ConversationType? Type, string? Cursor, int? Take) : IQuery<CursorPage<ConversationListItemDto>>;
