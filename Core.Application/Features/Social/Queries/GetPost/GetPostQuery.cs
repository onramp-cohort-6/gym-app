using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.Social.Contracts;

namespace Core.Application.Features.Social.Queries.GetPost;

/// <summary>One post, reel or story with my like flag (<c>GET /posts/{id}</c>).</summary>
[RequiresFeature(FeatureRegistry.Keys.GymSocial)]
public sealed record GetPostQuery(Guid PostId) : IQuery<PostDto>;
