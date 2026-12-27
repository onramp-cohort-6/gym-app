using Core.Application.Common.Cqrs;
using Core.Application.Common.Paging;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Gyms.Queries.GetJoinRequests;

/// <summary>
/// The join requests of the session gym (<c>GET /gyms/mine/join-requests</c>, <c>checkin.manage</c>): offset page,
/// <paramref name="Status"/> Pending (default) or Rejected. Any other status is a 422.
/// </summary>
public sealed record GetJoinRequestsQuery(int Page, int PageSize, GymMemberStatus? Status) : IQuery<PagedResponse<JoinRequestRowDto>>;
