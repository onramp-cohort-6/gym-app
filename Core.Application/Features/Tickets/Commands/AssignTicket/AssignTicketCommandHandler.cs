using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Tickets.Commands.CreateTicket;
using Core.Domain.Identity;

namespace Core.Application.Features.Tickets.Commands.AssignTicket;

public sealed class AssignTicketCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    ITicketRepository ticketRepository,
    IUserRepository userRepository,
    IUserActivityTimelineService activityTimeline) : IRequestHandler<AssignTicketCommand, Result>
{
    public async Task<Result> Handle(AssignTicketCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (!caller.PermissionNames.Contains(PermissionCatalog.Names.TicketsManage))
            return Result.Failure(Error.Forbidden("Ticket.Forbidden", "You do not have permission to assign tickets."));

        var ticket = await ticketRepository.GetByIdAsync(request.TicketId, cancellationToken);
        if (ticket is null)
            return Result.Failure(Error.NotFound("Ticket.NotFound", "Ticket not found."));

        var assignee = await userRepository.GetByIdAsync(request.AssigneeUserId, cancellationToken);
        if (assignee is null)
            return Result.Failure(Error.NotFound("Users.NotFound", "Assignee not found."));

        // A3 (Decision 4): a non-platform caller may only act on tickets of their current
        // workspace, and the assignee must hold an active membership in the ticket's workspace.
        if (!caller.IsPlatformAdmin && ticket.WorkspaceId != caller.WorkspaceId)
            return Result.Failure(Error.Forbidden("Ticket.OutOfScope", "Ticket is out of scope."));

        var assigneeMembership = await workspaceMembershipRepository.GetAsync(assignee.Id, ticket.WorkspaceId, cancellationToken);
        if (assigneeMembership is not { IsActive: true })
            return Result.Failure(Error.Forbidden("Tickets.AssigneeNotMember", "Assignee is not an active member of this workspace."));

        ticket.AssigneeUserId = assignee.Id;
        await ticketRepository.SaveChangesAsync(cancellationToken);

        await activityTimeline.RecordAsync(
            caller.UserId,
            "ASSIGN-TICKET",
            CreateTicketCommandHandler.TicketLabel(ticket.Id),
            (int)ticket.Status,
            comment: null,
            assignee: assignee.Id.ToString(),
            cancellationToken: cancellationToken);

        return Result.Success();
    }
}
