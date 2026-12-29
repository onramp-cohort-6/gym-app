using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.Social.Contracts;

namespace Core.Application.Features.Social.Commands.SetCommentLike;

/// <summary>Like (<c>PUT /comments/{id}/like</c>) or unlike (<c>DELETE</c>) a comment or reply; repeating either changes nothing.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymSocial)]
public sealed record SetCommentLikeCommand(Guid CommentId, bool Liked) : ICommand<LikeStateDto>;
