using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.Booking.Contracts;

namespace Core.Application.Features.Booking.Queries.GetService;

/// <summary>One service of the session gym (<c>GET /services/{id}</c>). Any member; an inactive one only for <c>services.manage</c>.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymServices)]
public sealed record GetServiceQuery(Guid Id) : IQuery<ServiceDto>;
