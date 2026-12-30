namespace Core.Application.Features.Ai.Contracts;

/// <summary>One gym-local day and AI feature of the usage page (docs/gym/api-contract.md, M11 AI usage).</summary>
/// <param name="Date">Gym-local day (serialized <c>ddMMyyyy</c>).</param>
/// <param name="Feature"><c>Assistant</c>, <c>Buddy</c>, <c>Coach</c> or <c>Embedding</c>.</param>
public sealed record AiUsageItemDto(DateOnly Date, string Feature, int Requests, long PromptTokens, long CompletionTokens, decimal CostUsd);

/// <summary>Sums of every row of the range.</summary>
public sealed record AiUsageTotalsDto(int Requests, long PromptTokens, long CompletionTokens, decimal CostUsd);

/// <summary>Answer of <c>GET /ai-usage</c>: the totals and one item per day and feature, oldest day first.</summary>
public sealed record AiUsageDto(AiUsageTotalsDto Totals, IReadOnlyList<AiUsageItemDto> Items);
