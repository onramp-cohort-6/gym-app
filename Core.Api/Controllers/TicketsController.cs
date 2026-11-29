using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Application.Features.Tickets.Commands.AddTicketComment;
using Core.Application.Features.Tickets.Commands.AssignTicket;
using Core.Application.Features.Tickets.Commands.CreateTicket;
using Core.Application.Features.Tickets.Commands.UpdateTicketStatus;
using Core.Application.Features.Tickets.Queries.GetMyTickets;
using Core.Application.Features.Tickets.Queries.GetTicketById;
using Core.Domain.Identity;

namespace Core.Api.Controllers;

[ApiController]
[Route("api/v1/tickets")]
[Authorize]
public sealed class TicketsController(IMediator mediator) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(CreateTicketCommand command, CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(command, cancellationToken));

    [HttpGet]
    public async Task<IActionResult> GetMine(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
        => this.ToActionResult(await mediator.Send(new GetMyTicketsQuery(page, pageSize), cancellationToken));

    [HttpGet("{ticketId:guid}")]
    public async Task<IActionResult> GetById(Guid ticketId, CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new GetTicketByIdQuery(ticketId), cancellationToken));

    [HttpPut("{ticketId:guid}/status")]
    public async Task<IActionResult> UpdateStatus(Guid ticketId, UpdateTicketStatusCommand command, CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(command with { TicketId = ticketId }, cancellationToken));

    [HttpPost("{ticketId:guid}/comments")]
    public async Task<IActionResult> AddComment(Guid ticketId, AddTicketCommentCommand command, CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(command with { TicketId = ticketId }, cancellationToken));

    [HttpPut("{ticketId:guid}/assignee")]
    [Authorize(Policy = PermissionCatalog.Policies.TicketsManage)]
    public async Task<IActionResult> Assign(Guid ticketId, AssignTicketCommand command, CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(command with { TicketId = ticketId }, cancellationToken));
}
