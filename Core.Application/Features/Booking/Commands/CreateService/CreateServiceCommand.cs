using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.Booking.Contracts;

namespace Core.Application.Features.Booking.Commands.CreateService;

/// <summary>A new service in the session gym (<c>POST /services</c>). The controller requires <c>services.manage</c>.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymServices)]
public sealed record CreateServiceCommand(SaveServiceRequest Service) : ICommand<ServiceDto>, ISaveServiceCommand;
