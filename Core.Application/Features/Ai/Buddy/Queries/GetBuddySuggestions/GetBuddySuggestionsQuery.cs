using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Paging;
using Core.Application.Features.Ai.Contracts;

namespace Core.Application.Features.Ai.Buddy.Queries.GetBuddySuggestions;

/// <summary>My suggested training partners (<c>GET /buddy-suggestions</c>); made on the first read and kept until they expire.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymAiBuddyMatching)]
public sealed record GetBuddySuggestionsQuery : IQuery<ListResponse<BuddySuggestionDto>>;
