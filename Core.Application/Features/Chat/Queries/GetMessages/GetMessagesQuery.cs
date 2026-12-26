using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Paging;
using Core.Application.Features.Chat.Contracts;

namespace Core.Application.Features.Chat.Queries.GetMessages;

/// <summary>A cursor page of messages, newest first (<c>GET /conversations/{id}/messages</c>).</summary>
[RequiresFeature(FeatureRegistry.Keys.GymChat)]
public sealed record GetMessagesQuery(Guid Id, string? Cursor, int? Take) : IQuery<CursorPage<ChatMessageDto>>;
