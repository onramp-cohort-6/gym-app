using Core.Application.Common.Cqrs;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Platform.Queries.GetAssistants;

/// <summary>Platform admin: every support user with their grants (capped).</summary>
public sealed record GetAssistantsQuery : IQuery<IReadOnlyList<AssistantSummaryRow>>;
