using Core.Application.Common.Cqrs;
using Core.Application.Common.Paging;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Gyms.Queries.LookupGymMembers;

/// <summary>
/// Finds an Active member of the session gym by name, username or member number for a staff picker
/// (<c>GET /gyms/mine/members/lookup</c>): at least 2 characters, at most 20 results, only id, name, photo and member number.
/// Needs <c>users.read</c>, <c>checkin.manage</c> or <c>payments.record</c>, checked by the handler.
/// </summary>
public sealed record LookupGymMembersQuery(string? Search) : IQuery<ListResponse<MemberLookupDto>>;
