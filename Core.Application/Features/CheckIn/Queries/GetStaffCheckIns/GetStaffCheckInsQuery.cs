using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Paging;
using Core.Application.Features.CheckIn.Contracts;

namespace Core.Application.Features.CheckIn.Queries.GetStaffCheckIns;

/// <summary>
/// The check-in log of the gym (<c>GET /check-ins</c>, <c>checkin.manage</c>): accepted and refused attempts between two
/// gym-local dates, newest first, optionally of one member, one status or one method.
/// </summary>
[RequiresFeature(FeatureRegistry.Keys.GymCheckIn)]
public sealed record GetStaffCheckInsQuery(
    DateOnly From, DateOnly To, int Page, int PageSize, Guid? UserId, CheckInStatus? Status, CheckInMethod? Method)
    : IQuery<PagedResponse<StaffCheckInDto>>;
