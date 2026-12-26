using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Paging;
using Core.Application.Features.Booking.Contracts;

namespace Core.Application.Features.Booking.Queries.GetServices;

/// <summary>
/// Services of the session gym, newest first (<c>GET /services</c>). Any member sees the active ones;
/// <c>services.manage</c> sees all. <see cref="Date"/> (gym-local) keeps the services with a session still to
/// start that day.
/// </summary>
[RequiresFeature(FeatureRegistry.Keys.GymServices)]
public sealed record GetServicesQuery(ServiceKind? Kind = null, DateOnly? Date = null, string? Cursor = null, int? Take = null)
    : IQuery<CursorPage<ServiceListItemDto>>;
