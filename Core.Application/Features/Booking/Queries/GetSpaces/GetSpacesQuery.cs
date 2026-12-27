using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Paging;
using Core.Application.Features.Booking.Contracts;

namespace Core.Application.Features.Booking.Queries.GetSpaces;

/// <summary>Every space of the session gym with its weekly hours (<c>GET /spaces</c>). The controller requires <c>services.manage</c>.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymServices)]
public sealed record GetSpacesQuery : IQuery<ListResponse<SpaceDto>>;
