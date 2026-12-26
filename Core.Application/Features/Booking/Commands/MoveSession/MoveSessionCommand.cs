using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.Booking.Contracts;

namespace Core.Application.Features.Booking.Commands.MoveSession;

/// <summary>Moves one scheduled session; its bookings stay (<c>PUT /sessions/{id}</c>). A null coach, space or capacity keeps the current one.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymServices)]
public sealed record MoveSessionCommand(Guid Id, UpdateSessionRequest Request) : ICommand<StaffSessionDto>;
