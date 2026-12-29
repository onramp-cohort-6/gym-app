using Core.Application.Common.Cqrs;
using Core.Application.Features.Ai.Contracts;

namespace Core.Application.Features.Ai.Usage.GetAiUsage;

/// <summary>
/// What the gym's AI features cost, per gym-local day and feature (<c>GET /ai-usage</c>, gym admin only). <c>From</c> and
/// <c>To</c> are gym-local dates, both inclusive and both required; the range is at most <see cref="GetAiUsageQueryValidator.MaxDays"/> days.
/// </summary>
public sealed record GetAiUsageQuery(DateOnly? From, DateOnly? To) : IQuery<AiUsageDto>;
