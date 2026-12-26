using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.Booking.Contracts;

namespace Core.Application.Features.Booking.Queries.GetCoachAvailability;

/// <summary>A coach's weekly hours and time off (<c>GET /coaches/{userId}/availability</c>).</summary>
[RequiresFeature(FeatureRegistry.Keys.GymServices)]
public sealed record GetCoachAvailabilityQuery(Guid CoachUserId) : IQuery<CoachAvailabilityDto>;
