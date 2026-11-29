using Core.Application.Common.Cqrs;

namespace Core.Application.Features.FeatureSwitches.Queries.GetWorkspaceFeatures;

/// <summary>Platform admin: every registry feature with the organisation's own switch; <c>Available</c> is false where the platform switched it off.</summary>
public sealed record GetWorkspaceFeaturesQuery(Guid WorkspaceId) : IQuery<IReadOnlyList<FeatureSwitchItem>>;
