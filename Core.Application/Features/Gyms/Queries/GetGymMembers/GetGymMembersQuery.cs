using Core.Application.Common.Cqrs;
using Core.Application.Common.Paging;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Gyms.Queries.GetGymMembers;

/// <summary>
/// The members of the session gym for staff (<c>GET /gyms/mine/members</c>, <c>users.read</c>): offset page, searched by
/// name, username or member number, filtered by status (default <see cref="GymMemberStatus.Active"/>) and role name.
/// </summary>
public sealed record GetGymMembersQuery(int Page, int PageSize, string? Search, GymMemberStatus? Status, string? Role) : IQuery<PagedResponse<GymMemberRowDto>>;
