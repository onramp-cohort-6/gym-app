using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.Booking.Contracts;

namespace Core.Application.Features.Booking.Commands.UpdateService;

/// <summary>
/// Changes a service of the session gym (<c>PUT /services/{id}</c>); it is switched off with IsActive, never deleted.
/// Existing sessions keep their own length and capacity. The controller requires <c>services.manage</c>.
/// </summary>
[RequiresFeature(FeatureRegistry.Keys.GymServices)]
public sealed record UpdateServiceCommand(Guid Id, SaveServiceRequest Service) : ICommand<ServiceDto>, ISaveServiceCommand;
