using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Tickets;

namespace Core.Application.Features.Tickets.Commands.CreateTicket;

public sealed class CreateTicketCommandHandler(
    ICallerContextService callerContextService,
    ITicketRepository ticketRepository,
    IUserActivityTimelineService activityTimeline) : IRequestHandler<CreateTicketCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreateTicketCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<Guid>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var ticket = new Ticket
        {
            Id = Guid.NewGuid(),
            WorkspaceId = caller.WorkspaceId,
            CreatedByUserId = caller.UserId,
            Title = request.Title,
            Status = TicketStatus.Open
        };

        ticketRepository.Add(ticket);
        await ticketRepository.SaveChangesAsync(cancellationToken);

        await activityTimeline.RecordAsync(
            caller.UserId,
            "CREATE-TICKET",
            TicketLabel(ticket.Id),
            (int)ticket.Status,
            comment: null,
            assignee: null,
            cancellationToken: cancellationToken);

        return Result<Guid>.Success(ticket.Id);
    }

    internal static string TicketLabel(Guid ticketId) => $"TICKET-{ticketId.ToString()[..8].ToUpperInvariant()}";
}
