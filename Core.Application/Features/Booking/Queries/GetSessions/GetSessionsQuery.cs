using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Paging;
using Core.Application.Features.Booking.Contracts;

namespace Core.Application.Features.Booking.Queries.GetSessions;

/// <summary>Staff timetable between two gym-local dates, at most 31 days (<c>GET /sessions</c>).</summary>
[RequiresFeature(FeatureRegistry.Keys.GymServices)]
public sealed record GetSessionsQuery(
    DateOnly From, DateOnly To, Guid? ServiceId = null, Guid? CoachUserId = null, Guid? SpaceId = null, SessionStatus? Status = null)
    : IQuery<ListResponse<StaffSessionDto>>;
