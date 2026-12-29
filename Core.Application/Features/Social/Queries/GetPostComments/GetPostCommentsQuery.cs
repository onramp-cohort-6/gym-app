using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Paging;
using Core.Application.Features.Social.Contracts;

namespace Core.Application.Features.Social.Queries.GetPostComments;

/// <summary>A cursor page, newest first.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymSocial)]
public sealed record GetPostCommentsQuery(Guid PostId, string? Cursor, int? Take) : IQuery<CursorPage<CommentDto>>;
