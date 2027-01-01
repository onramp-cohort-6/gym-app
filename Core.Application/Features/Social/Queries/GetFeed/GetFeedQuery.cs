using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Paging;
using Core.Application.Features.Social.Contracts;

namespace Core.Application.Features.Social.Queries.GetFeed;

/// <summary>A cursor page of the gym feed (<c>GET /feed</c>) or of its reels only (<c>GET /reels</c>), newest first.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymSocial)]
public sealed record GetFeedQuery(string? Cursor, int? Take, bool ReelsOnly = false) : IQuery<CursorPage<PostDto>>;
