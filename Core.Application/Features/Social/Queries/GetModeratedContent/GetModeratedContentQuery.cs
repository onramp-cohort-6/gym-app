using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Paging;
using Core.Application.Features.Social.Contracts;

namespace Core.Application.Features.Social.Queries.GetModeratedContent;

/// <summary>The staff moderation list (<c>GET /moderation/content</c>): posts, reels, stories and comments, newest first.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymSocial)]
public sealed record GetModeratedContentQuery(int Page, int PageSize, ModerationContentType? Type, ModerationContentStatus? Status)
    : IQuery<PagedResponse<ModeratedContentDto>>;
