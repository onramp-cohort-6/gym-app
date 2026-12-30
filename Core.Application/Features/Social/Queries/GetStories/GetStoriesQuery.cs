using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Paging;
using Core.Application.Features.Social.Contracts;

namespace Core.Application.Features.Social.Queries.GetStories;

/// <summary>The gym's active stories grouped by author, unseen first (<c>GET /stories</c>).</summary>
[RequiresFeature(FeatureRegistry.Keys.GymSocial)]
public sealed record GetStoriesQuery : IQuery<ListResponse<StoryGroupDto>>;
