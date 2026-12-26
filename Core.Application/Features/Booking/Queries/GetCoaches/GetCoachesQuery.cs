using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Paging;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Booking.Queries.GetCoaches;

/// <summary>Coaches of the session gym (<c>GET /coaches</c>). Needs services.manage or availability.manage.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymServices)]
public sealed record GetCoachesQuery : IQuery<ListResponse<MemberRef>>;
