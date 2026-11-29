using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Tickets.Commands.CreateTicket;
using Core.Domain.Identity;
using Core.Domain.Tickets;

namespace Core.Application.Features.Tickets.Commands.AddTicketComment;

public sealed class AddTicketCommentCommandHandler(
    ICallerContextService callerContextService,
    ITicketRepository ticketRepository,
    IUserActivityTimelineService activityTimeline) : IRequestHandler<AddTicketCommentCommand, Result>
{
    public async Task<Result> Handle(AddTicketCommentCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var ticket = await ticketRepository.GetByIdAsync(request.TicketId, cancellationToken);
        if (ticket is null)
            return Result.Failure(Error.NotFound("Ticket.NotFound", "Ticket not found."));

        // A3 (Decision 4): a non-platform caller may only act on tickets of their current workspace.
        if (!caller.IsPlatformAdmin && ticket.WorkspaceId != caller.WorkspaceId)
            return Result.Failure(Error.Forbidden("Ticket.OutOfScope", "Ticket is out of scope."));

        var canManageAny = caller.PermissionNames.Contains(PermissionCatalog.Names.TicketsManage);
        if (!canManageAny && ticket.CreatedByUserId != caller.UserId && ticket.AssigneeUserId != caller.UserId)
            return Result.Failure(Error.Forbidden("Ticket.Forbidden", "You cannot comment on this ticket."));

        ticketRepository.AddComment(new TicketComment
        {
            Id = Guid.NewGuid(),
            TicketId = ticket.Id,
            AuthorUserId = caller.UserId,
            Body = request.Body,
            CreatedAt = DateTimeOffset.UtcNow
        });

        await ticketRepository.SaveChangesAsync(cancellationToken);

        await activityTimeline.RecordAsync(
            caller.UserId,
            "COMMENT",
            CreateTicketCommandHandler.TicketLabel(ticket.Id),
            (int)ticket.Status,
            comment: request.Body,
            assignee: ticket.AssigneeUserId?.ToString(),
            cancellationToken: cancellationToken);

        return Result.Success();
    }
}
