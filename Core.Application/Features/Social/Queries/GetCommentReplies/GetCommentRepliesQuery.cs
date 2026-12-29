using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Paging;
using Core.Application.Features.Social.Contracts;

namespace Core.Application.Features.Social.Queries.GetCommentReplies;

/// <summary>A cursor page, newest first.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymSocial)]
public sealed record GetCommentRepliesQuery(Guid CommentId, string? Cursor, int? Take) : IQuery<CursorPage<CommentDto>>;
