using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.Social.Contracts;

namespace Core.Application.Features.Social.Commands.HideContent;

/// <summary>What staff moderate: a post (also a reel or story) or a comment.</summary>
public enum ModeratedKind { Post, Comment }

/// <summary>Staff hide a post or comment (<c>POST /moderation/posts|comments/{id}/hide</c>); it leaves the app at once.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymSocial)]
public sealed record HideContentCommand(ModeratedKind Kind, Guid Id, string Reason) : ICommand<ModerationResultDto>;
