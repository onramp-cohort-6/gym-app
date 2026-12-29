using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;

namespace Core.Application.Features.Social.Commands.DeleteComment;

/// <summary>Soft-delete my own comment or reply (<c>DELETE /comments/{id}</c>).</summary>
[RequiresFeature(FeatureRegistry.Keys.GymSocial)]
public sealed record DeleteCommentCommand(Guid CommentId) : ICommand;
