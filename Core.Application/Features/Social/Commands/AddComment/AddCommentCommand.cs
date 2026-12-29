using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.Social.Contracts;

namespace Core.Application.Features.Social.Commands.AddComment;

/// <summary>Comment on a post, or reply to a top-level comment (<c>POST /posts/{id}/comments</c>).</summary>
[RequiresFeature(FeatureRegistry.Keys.GymSocial)]
public sealed record AddCommentCommand(Guid PostId, CreateCommentRequest Comment) : ICommand<CommentDto>;
