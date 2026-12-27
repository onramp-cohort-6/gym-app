using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.Booking.Contracts;

namespace Core.Application.Features.Booking.Commands.CreateSpace;

/// <summary>A new space with its hours in the session gym (<c>POST /spaces</c>). The controller requires <c>services.manage</c>.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymServices)]
public sealed record CreateSpaceCommand(SaveSpaceRequest Space) : ICommand<SpaceDto>, ISaveSpaceCommand;
