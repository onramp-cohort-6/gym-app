using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;

namespace Core.Application.Features.Social.Commands.DeletePost;

/// <summary>Soft-delete my own post, reel or story (<c>DELETE /posts/{id}</c>).</summary>
[RequiresFeature(FeatureRegistry.Keys.GymSocial)]
public sealed record DeletePostCommand(Guid PostId) : ICommand;
