using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.Social.Contracts;

namespace Core.Application.Features.Social.Commands.SetPostLike;

/// <summary>Like (<c>PUT /posts/{id}/like</c>) or unlike (<c>DELETE</c>) a post; repeating either changes nothing.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymSocial)]
public sealed record SetPostLikeCommand(Guid PostId, bool Liked) : ICommand<LikeStateDto>;
