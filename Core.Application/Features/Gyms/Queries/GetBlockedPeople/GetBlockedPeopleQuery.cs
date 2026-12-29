using Core.Application.Common.Cqrs;
using Core.Application.Common.Paging;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Gyms.Queries.GetBlockedPeople;

/// <summary>The people the session gym blocked (<c>GET /gyms/mine/blocks</c>, <c>checkin.manage</c>): offset page, newest first.</summary>
public sealed record GetBlockedPeopleQuery(int Page, int PageSize) : IQuery<PagedResponse<BlockedPersonDto>>;
