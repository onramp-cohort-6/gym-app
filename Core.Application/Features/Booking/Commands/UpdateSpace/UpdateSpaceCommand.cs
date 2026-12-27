using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.Booking.Contracts;

namespace Core.Application.Features.Booking.Commands.UpdateSpace;

/// <summary>Replaces a space's fields and its whole set of hours (<c>PUT /spaces/{id}</c>). The controller requires <c>services.manage</c>.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymServices)]
public sealed record UpdateSpaceCommand(Guid Id, SaveSpaceRequest Space) : ICommand<SpaceDto>, ISaveSpaceCommand;
