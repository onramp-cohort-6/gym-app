using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.Social.Contracts;

namespace Core.Application.Features.Social.Commands.CreatePost;

/// <summary>Create a post with one image, a reel with one video, or a 24 h story with one image or video (<c>POST /posts</c>).</summary>
[RequiresFeature(FeatureRegistry.Keys.GymSocial)]
public sealed record CreatePostCommand(CreatePostRequest Post) : ICommand<PostDto>;
