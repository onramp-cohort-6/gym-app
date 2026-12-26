using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.Booking.Contracts;

namespace Core.Application.Features.Booking.Commands.CancelSession;

/// <summary>Cancels one session and its open bookings (<c>POST /sessions/{id}/cancel</c>).</summary>
[RequiresFeature(FeatureRegistry.Keys.GymServices)]
public sealed record CancelSessionCommand(Guid Id, CancelSessionRequest Request) : ICommand<SessionCancelledDto>;
