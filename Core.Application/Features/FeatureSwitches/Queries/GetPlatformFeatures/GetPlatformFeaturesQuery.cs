using Core.Application.Common.Cqrs;

namespace Core.Application.Features.FeatureSwitches.Queries.GetPlatformFeatures;

/// <summary>Platform admin: every registry feature with its platform-level switch.</summary>
public sealed record GetPlatformFeaturesQuery : IQuery<IReadOnlyList<FeatureSwitchItem>>;
