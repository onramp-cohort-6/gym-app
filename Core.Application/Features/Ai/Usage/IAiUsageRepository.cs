using Core.Domain.Ai;

namespace Core.Application.Features.Ai.Usage;

/// <summary>One logged model call, reduced to what the usage page sums.</summary>
public sealed record AiUsageRow(DateTimeOffset CreatedAt, AiUsageFeature Feature, int PromptTokens, int CompletionTokens, decimal CostUsd);

public interface IAiUsageRepository
{
    /// <summary>The calls of one gym created in [<paramref name="fromUtc"/>, <paramref name="toUtc"/>), failed calls included (they cost tokens too).</summary>
    Task<IReadOnlyList<AiUsageRow>> ListAsync(Guid workspaceId, DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken cancellationToken = default);
}
