using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.Booking.Contracts;

namespace Core.Application.Features.Booking.Commands.AddCoachTimeOff;

/// <summary>Adds time off for a coach (<c>POST /coaches/{userId}/time-off</c>).</summary>
[RequiresFeature(FeatureRegistry.Keys.GymServices)]
public sealed record AddCoachTimeOffCommand(Guid CoachUserId, DateTimeOffset StartsAt, DateTimeOffset EndsAt, string? Reason)
    : ICommand<TimeOffDto>;
