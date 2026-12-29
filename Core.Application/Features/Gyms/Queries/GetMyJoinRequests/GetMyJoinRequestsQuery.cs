using Core.Application.Common.Cqrs;
using Core.Application.Common.Paging;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Gyms.Queries.GetMyJoinRequests;

/// <summary>The caller's waiting joins in every gym, from the directory and from a code (<c>GET /me/join-requests</c>).</summary>
public sealed record GetMyJoinRequestsQuery : IQuery<ListResponse<MyJoinRequestDto>>;
