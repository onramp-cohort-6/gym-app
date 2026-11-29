using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Tickets.Queries.GetMyTickets;

public sealed class GetMyTicketsQueryHandler(
    ICallerContextService callerContextService,
    ITicketRepository ticketRepository) : IRequestHandler<GetMyTicketsQuery, Result<GetMyTicketsResponse>>
{
    public async Task<Result<GetMyTicketsResponse>> Handle(GetMyTicketsQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<GetMyTicketsResponse>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var page = request.Page < 1 ? 1 : request.Page;
        var pageSize = request.PageSize < 1 ? 20 : request.PageSize > 100 ? 100 : request.PageSize;

        // A3 (Decision 4): non-platform callers see tickets of their current workspace only;
        // a platform admin keeps the cross-workspace view of their own tickets.
        var workspaceScope = caller.IsPlatformAdmin ? (Guid?)null : caller.WorkspaceId;
        var (items, totalCount) = await ticketRepository.GetPagedForUserAsync(caller.UserId, workspaceScope, page, pageSize, cancellationToken);

        var data = items.Select(t => new TicketSummaryResponse(
            t.Id, t.Title, t.Status, t.CreatedByUserId, t.AssigneeUserId, t.CreatedAt)).ToList();

        return Result<GetMyTicketsResponse>.Success(new GetMyTicketsResponse(data, totalCount, page, pageSize));
    }
}
