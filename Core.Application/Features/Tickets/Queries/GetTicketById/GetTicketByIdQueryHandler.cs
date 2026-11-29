using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Application.Features.Tickets.Queries.GetTicketById;

public sealed class GetTicketByIdQueryHandler(
    ICallerContextService callerContextService,
    ITicketRepository ticketRepository) : IRequestHandler<GetTicketByIdQuery, Result<TicketDetailResponse>>
{
    public async Task<Result<TicketDetailResponse>> Handle(GetTicketByIdQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<TicketDetailResponse>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var ticket = await ticketRepository.GetByIdWithCommentsAsync(request.TicketId, cancellationToken);
        if (ticket is null)
            return Result<TicketDetailResponse>.Failure(Error.NotFound("Ticket.NotFound", "Ticket not found."));

        // A3 (Decision 4): tickets live inside their workspace — a non-platform caller may
        // only act on tickets of their current workspace.
        if (!caller.IsPlatformAdmin && ticket.WorkspaceId != caller.WorkspaceId)
            return Result<TicketDetailResponse>.Failure(Error.Forbidden("Ticket.OutOfScope", "Ticket is out of scope."));

        var canManageAny = caller.PermissionNames.Contains(PermissionCatalog.Names.TicketsManage);
        if (!canManageAny && ticket.CreatedByUserId != caller.UserId && ticket.AssigneeUserId != caller.UserId)
            return Result<TicketDetailResponse>.Failure(Error.Forbidden("Ticket.Forbidden", "You cannot view this ticket."));

        var response = new TicketDetailResponse(
            ticket.Id, ticket.Title, ticket.Status, ticket.CreatedByUserId, ticket.AssigneeUserId, ticket.CreatedAt,
            ticket.Comments
                .OrderBy(c => c.CreatedAt)
                .Select(c => new TicketCommentResponse(c.Id, c.AuthorUserId, c.Body, c.CreatedAt))
                .ToList());

        return Result<TicketDetailResponse>.Success(response);
    }
}
