using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Paging;
using Core.Application.Features.Booking.Contracts;

namespace Core.Application.Features.Booking.Queries.GetServiceSessions;

/// <summary>
/// The sessions of one service between two gym-local dates, at most 31 days, with the caller's own booking
/// (<c>GET /services/{id}/sessions</c>). Any member; an inactive service is 404 without <c>services.manage</c>.
/// </summary>
[RequiresFeature(FeatureRegistry.Keys.GymServices)]
public sealed record GetServiceSessionsQuery(Guid ServiceId, DateOnly From, DateOnly To, Guid? CoachUserId = null)
    : IQuery<ListResponse<ServiceSessionDto>>;
