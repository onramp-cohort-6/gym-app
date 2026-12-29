using Core.Application.Common.Cqrs;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Gyms.Queries.GetMemberProfile;

/// <summary>
/// Another member's profile in the session gym (<c>GET /gyms/mine/members/{userId}/profile</c>, any active member): the
/// public fields, the level and the badges, nothing else. 404 <c>Member.NotFound</c> for a person who is not an active member
/// of this gym (also another gym's person). <c>IsPartner</c> and <c>ConversationId</c> stay false and null until the partnerships
/// of M8.3 exist.
/// </summary>
public sealed record GetMemberProfileQuery(Guid UserId) : IQuery<MemberProfileDto>;
