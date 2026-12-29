using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.Points.Contracts;

namespace Core.Application.Features.Points.Queries.GetLeaderboard;

/// <summary>
/// The top 10 of this gym-local month or of all time, and the caller's own place (<c>GET /leaderboards</c>). Any member.
/// Staff, former and opted-out members are left out; equal points share a rank.
/// </summary>
[RequiresFeature(FeatureRegistry.Keys.GymCheckIn)]
public sealed record GetLeaderboardQuery(LeaderboardPeriod Period) : IQuery<LeaderboardDto>;
