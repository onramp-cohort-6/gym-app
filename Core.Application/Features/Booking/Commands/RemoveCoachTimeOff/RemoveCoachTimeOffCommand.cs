using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;

namespace Core.Application.Features.Booking.Commands.RemoveCoachTimeOff;

/// <summary>Removes a time-off entry (<c>DELETE /coaches/{userId}/time-off/{id}</c>).</summary>
[RequiresFeature(FeatureRegistry.Keys.GymServices)]
public sealed record RemoveCoachTimeOffCommand(Guid CoachUserId, Guid TimeOffId) : ICommand;
