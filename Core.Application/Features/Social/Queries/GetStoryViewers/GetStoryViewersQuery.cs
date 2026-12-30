using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Paging;
using Core.Application.Features.Social.Contracts;

namespace Core.Application.Features.Social.Queries.GetStoryViewers;

/// <summary>Who watched my story, latest first (<c>GET /stories/{id}/viewers</c>).</summary>
[RequiresFeature(FeatureRegistry.Keys.GymSocial)]
public sealed record GetStoryViewersQuery(Guid StoryId, string? Cursor, int? Take) : IQuery<CursorPage<StoryViewerDto>>;
