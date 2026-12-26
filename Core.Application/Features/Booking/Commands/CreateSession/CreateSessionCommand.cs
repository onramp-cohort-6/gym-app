using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.Booking.Contracts;

namespace Core.Application.Features.Booking.Commands.CreateSession;

/// <summary>One session, or a weekly series with <c>RepeatUntil</c> (<c>POST /sessions</c>). The controller requires <c>services.manage</c>.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymServices)]
public sealed record CreateSessionCommand(CreateSessionRequest Request) : ICommand<SessionsCreatedDto>;
