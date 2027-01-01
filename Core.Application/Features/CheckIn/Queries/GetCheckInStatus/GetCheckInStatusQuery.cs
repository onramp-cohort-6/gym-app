using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.CheckIn.Contracts;

namespace Core.Application.Features.CheckIn.Queries.GetCheckInStatus;

/// <summary>Whether the caller checked in on the gym-local day, plus the gym location and radius (<c>GET /check-ins/status</c>).</summary>
[RequiresFeature(FeatureRegistry.Keys.GymCheckIn)]
public sealed record GetCheckInStatusQuery : IQuery<CheckInStatusDto>;
