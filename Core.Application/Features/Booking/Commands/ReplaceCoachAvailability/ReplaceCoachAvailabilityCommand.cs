using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.Booking.Contracts;

namespace Core.Application.Features.Booking.Commands.ReplaceCoachAvailability;

/// <summary>Replaces a coach's whole weekly set (<c>PUT /coaches/{userId}/availability</c>). An empty list clears it.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymServices)]
public sealed record ReplaceCoachAvailabilityCommand(Guid CoachUserId, IReadOnlyList<AvailabilitySlotDto> Weekly)
    : ICommand<WeeklyAvailabilityDto>;
