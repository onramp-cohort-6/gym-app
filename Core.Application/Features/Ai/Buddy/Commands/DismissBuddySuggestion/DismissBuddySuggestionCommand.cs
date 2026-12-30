using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;

namespace Core.Application.Features.Ai.Buddy.Commands.DismissBuddySuggestion;

/// <summary>Hide one of my suggestions for good (<c>POST /buddy-suggestions/{id}/dismiss</c>).</summary>
[RequiresFeature(FeatureRegistry.Keys.GymAiBuddyMatching)]
public sealed record DismissBuddySuggestionCommand(Guid Id) : ICommand;
