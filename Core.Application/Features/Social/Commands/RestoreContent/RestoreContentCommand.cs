using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.Social.Commands.HideContent;
using Core.Application.Features.Social.Contracts;

namespace Core.Application.Features.Social.Commands.RestoreContent;

/// <summary>Staff restore a post or comment they hid (<c>POST /moderation/posts|comments/{id}/restore</c>).</summary>
[RequiresFeature(FeatureRegistry.Keys.GymSocial)]
public sealed record RestoreContentCommand(ModeratedKind Kind, Guid Id, string? Reason) : ICommand<ModerationResultDto>;
