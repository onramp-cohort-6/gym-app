using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;

namespace Core.Application.Features.Social.Commands.RecordStoryView;

/// <summary>I watched a story (<c>POST /stories/{id}/views</c>); repeating it changes nothing.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymSocial)]
public sealed record RecordStoryViewCommand(Guid StoryId) : ICommand;
