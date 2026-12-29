using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.Points.Contracts;

namespace Core.Application.Features.Points.Queries.GetMyPoints;

/// <summary>The caller's points screen in the session gym (<c>GET /me/points</c>): balance, level, streak and this gym-local week.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymCheckIn)]
public sealed record GetMyPointsQuery : IQuery<PointsSummaryDto>;
