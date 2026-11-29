using Core.Application.Common.Cqrs;

namespace Core.Application.Features.FeatureSwitches.Queries.GetMembershipFeatures;

/// <summary>
/// Organisation admin (or platform admin): the features one member of the organisation can have.
/// <c>Available</c> is false where the platform or the organisation switched the feature off.
/// </summary>
public sealed record GetMembershipFeaturesQuery(Guid WorkspaceId, Guid UserId) : IQuery<IReadOnlyList<FeatureSwitchItem>>;
