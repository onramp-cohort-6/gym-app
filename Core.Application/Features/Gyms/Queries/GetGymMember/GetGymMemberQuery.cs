using Core.Application.Common.Cqrs;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Gyms.Queries.GetGymMember;

/// <summary>
/// One member of the session gym for staff (<c>GET /gyms/mine/members/{userId}</c>, <c>users.read</c>). 404
/// <c>Member.NotFound</c> for a user with no membership in this gym. The subscription and open dues stay empty until the
/// membership tables (M2) exist.
/// </summary>
public sealed record GetGymMemberQuery(Guid UserId) : IQuery<GymMemberDetailDto>;
